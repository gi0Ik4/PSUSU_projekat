using System;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace ScadaGUI.Sound
{
    /// <summary>Tipovi zvucnih signala u aplikaciji.</summary>
    public enum SoundType
    {
        /// <summary>Alarm se aktivirao (najvazniji zvuk).</summary>
        Alarm,

        /// <summary>Uspesna akcija (sacuvan tag, generisan izvestaj, uspesan import...).</summary>
        Success,

        /// <summary>Greska / neuspela validacija.</summary>
        Error
    }

    /// <summary>
    /// Centralno mesto za reprodukciju zvuka (dodatna funkcionalnost: "Zvuk").
    ///
    /// Tri stvari koje resava:
    ///
    /// 1) NITI. Alarmi se aktiviraju iz pozadinskih skenirajucih niti
    ///    (AnalogInput.ScanLoop -> EvaluateAlarms -> AlarmActivated event).
    ///    MediaPlayer je DispatcherObject i sme se koristiti samo sa UI niti,
    ///    pa Play() uvek marshall-uje poziv na Dispatcher preko BeginInvoke.
    ///
    /// 2) THROTTLING. Ako vrednost "treperi" oko granice, alarm bi mogao da
    ///    okida vise puta u sekundi i zvuk bi zvucao kao mitraljez. Zato se
    ///    isti tip zvuka ne pusta cesce od MinIntervalMs.
    ///
    /// 3) JACINA ZVUKA. Reprodukcija ide ISKLJUCIVO preko MediaPlayer-a, jer
    ///    jedino on podrzava Volume (0.0 - 1.0).
    ///    System.Media.SystemSounds IGNORISE jacinu (uvek svira na sistemskoj
    ///    glasnoci), pa se NE koristi. Ako korisnik nije ubacio svoje .wav
    ///    fajlove u folder Sounds\, aplikacija ih GENERISE SAMA: sintetizuje
    ///    sinusni ton i upise mali .wav u temp folder. Tako slajder za jacinu
    ///    radi uvek, cak i bez ijednog eksternog audio fajla.
    /// </summary>
    public class SoundManager : INotifyPropertyChanged
    {
        /// <summary>Minimalni razmak izmedju dva ista zvuka (anti-spam).</summary>
        private const int MinIntervalMs = 1200;

        private const string SoundsFolder = "Sounds";

        public static SoundManager Instance { get; } = new SoundManager();

        public event PropertyChangedEventHandler PropertyChanged;

        private SoundManager() { }

        // ===== Podesavanja =====

        private bool _isMuted;

        /// <summary>Globalno iskljucenje zvuka.</summary>
        public bool IsMuted
        {
            get { return _isMuted; }
            set
            {
                if (_isMuted == value) return;
                _isMuted = value;

                OnPropertyChanged("IsMuted");
                OnPropertyChanged("IsSoundEnabled");

                DataConcentrator.Logging.Logger.Log("SoundMuted", value.ToString());
            }
        }

        /// <summary>Inverzija od IsMuted - zgodno za direktan bind na CheckBox "Zvuk".</summary>
        public bool IsSoundEnabled
        {
            get { return !_isMuted; }
            set { IsMuted = !value; }
        }

        private double _volume = 0.8;

        /// <summary>Jacina zvuka, 0.0 - 1.0.</summary>
        public double Volume
        {
            get { return _volume; }
            set
            {
                double clamped = Math.Max(0.0, Math.Min(1.0, value));
                if (Math.Abs(_volume - clamped) < 0.001) return;

                _volume = clamped;

                // Ako zvuk bas sada svira, promeni mu jacinu odmah
                // (da se cuje efekat dok se slajder vuce).
                if (_player != null)
                {
                    try { _player.Volume = clamped; }
                    catch { /* ignorisi - nije kriticno */ }
                }

                OnPropertyChanged("Volume");
            }
        }

        // ===== Reprodukcija =====

        private DateTime _lastAlarmPlayed = DateTime.MinValue;
        private DateTime _lastSuccessPlayed = DateTime.MinValue;
        private DateTime _lastErrorPlayed = DateTime.MinValue;

        private readonly object _throttleLock = new object();

        /// <summary>Pusta zvuk zadatog tipa. Bezbedno je pozvati iz BILO KOJE niti.</summary>
        public void Play(SoundType type)
        {
            if (IsMuted) return;
            if (!PassesThrottle(type)) return;

            var app = Application.Current;
            if (app == null) return;

            // Alarm dolazi iz pozadinske niti -> prebaci se na UI nit.
            if (app.Dispatcher.CheckAccess())
                PlayCore(type);
            else
                app.Dispatcher.BeginInvoke(new Action(() => PlayCore(type)));
        }

        /// <summary>Provera da li je proslo dovoljno vremena od poslednjeg istog zvuka.</summary>
        private bool PassesThrottle(SoundType type)
        {
            lock (_throttleLock)
            {
                DateTime now = DateTime.Now;
                DateTime last;

                switch (type)
                {
                    case SoundType.Alarm: last = _lastAlarmPlayed; break;
                    case SoundType.Success: last = _lastSuccessPlayed; break;
                    default: last = _lastErrorPlayed; break;
                }

                if ((now - last).TotalMilliseconds < MinIntervalMs)
                    return false;

                switch (type)
                {
                    case SoundType.Alarm: _lastAlarmPlayed = now; break;
                    case SoundType.Success: _lastSuccessPlayed = now; break;
                    default: _lastErrorPlayed = now; break;
                }

                return true;
            }
        }

        /// <summary>
        /// MediaPlayer se drzi u polju: da je lokalna promenljiva, GC bi ga mogao
        /// pokupiti pre nego sto zvuk zavrsi (poznata WPF zamka).
        /// </summary>
        private MediaPlayer _player;

        /// <summary>Stvarna reprodukcija - poziva se ISKLJUCIVO sa UI niti.</summary>
        private void PlayCore(SoundType type)
        {
            try
            {
                string path = ResolveSoundFile(type);
                if (path == null) return;

                if (_player == null)
                    _player = new MediaPlayer();

                _player.Open(new Uri(path, UriKind.Absolute));
                _player.Volume = Volume;   // <-- jacina se primenjuje ovde
                _player.Play();
            }
            catch (Exception ex)
            {
                // Zvuk nikada ne sme da srusi aplikaciju - u najgorem slucaju se samo ne cuje.
                DataConcentrator.Logging.Logger.Log("SoundError", ex.Message);
            }
        }

        /// <summary>
        /// Vraca putanju do .wav fajla za dati tip zvuka.
        /// Prvo trazi korisnicki fajl u Sounds\ pored .exe (alarm.wav / success.wav / error.wav).
        /// Ako ga nema, generise ga sam (samo prvi put) u temp folderu.
        /// </summary>
        private static string ResolveSoundFile(SoundType type)
        {
            string fileName = GetFileName(type);

            // 1) Korisnicki .wav pored .exe?
            string userPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, SoundsFolder, fileName);

            if (File.Exists(userPath))
                return userPath;

            // 2) U suprotnom - generisi ga.
            string generatedPath = Path.Combine(
                Path.GetTempPath(), "ScadaGUI_" + fileName);

            if (!File.Exists(generatedPath))
                GenerateWav(generatedPath, type);

            return File.Exists(generatedPath) ? generatedPath : null;
        }

        private static string GetFileName(SoundType type)
        {
            switch (type)
            {
                case SoundType.Alarm: return "alarm.wav";
                case SoundType.Success: return "success.wav";
                default: return "error.wav";
            }
        }

        // ===== Sinteza .wav fajla =====

        private const int SampleRate = 44100;

        /// <summary>
        /// Generise mali WAV fajl (16-bit mono PCM) sa prepoznatljivim tonom za svaki tip:
        ///   Alarm   - ostri visoki "bip-bip" (naizmenicno 880 i 1100 Hz)
        ///   Success - kratak uzlazni dvozvuk (660 -> 880 Hz)
        ///   Error   - nizak "buzz" (220 -> 180 Hz)
        ///
        /// Zasto uopste generisemo fajl, umesto SystemSounds?
        /// Zato sto SystemSounds ne podrzava jacinu zvuka. MediaPlayer je podrzava,
        /// ali njemu treba fajl - pa mu ga napravimo.
        /// </summary>
        private static void GenerateWav(string path, SoundType type)
        {
            try
            {
                double[] freqs;
                int toneMs;

                switch (type)
                {
                    case SoundType.Alarm:
                        freqs = new double[] { 880, 1100, 880, 1100 };
                        toneMs = 130;
                        break;

                    case SoundType.Success:
                        freqs = new double[] { 660, 880 };
                        toneMs = 110;
                        break;

                    default: // Error
                        freqs = new double[] { 220, 180 };
                        toneMs = 160;
                        break;
                }

                int samplesPerTone = SampleRate * toneMs / 1000;
                int totalSamples = samplesPerTone * freqs.Length;
                int dataBytes = totalSamples * 2;   // 16-bit => 2 bajta po odbirku

                using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
                using (var bw = new BinaryWriter(fs))
                {
                    // ---- WAV zaglavlje (RIFF / PCM / 16-bit / mono) ----
                    bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                    bw.Write(36 + dataBytes);
                    bw.Write(new char[] { 'W', 'A', 'V', 'E' });

                    bw.Write(new char[] { 'f', 'm', 't', ' ' });
                    bw.Write(16);                  // velicina fmt bloka
                    bw.Write((short)1);            // format = PCM
                    bw.Write((short)1);            // broj kanala = mono
                    bw.Write(SampleRate);          // ucestanost odabiranja
                    bw.Write(SampleRate * 2);      // byte rate
                    bw.Write((short)2);            // block align
                    bw.Write((short)16);           // bita po odbirku

                    bw.Write(new char[] { 'd', 'a', 't', 'a' });
                    bw.Write(dataBytes);

                    // ---- Odbirci ----
                    int fade = SampleRate / 200;   // ~5 ms fade, da nema "klika" na spojevima

                    foreach (double freq in freqs)
                    {
                        for (int i = 0; i < samplesPerTone; i++)
                        {
                            double sample = Math.Sin(2 * Math.PI * freq * i / SampleRate);

                            // Envelope (fade-in / fade-out)
                            double env = 1.0;
                            if (i < fade)
                                env = (double)i / fade;
                            else if (i > samplesPerTone - fade)
                                env = (double)(samplesPerTone - i) / fade;

                            short pcm = (short)(sample * env * short.MaxValue * 0.6);
                            bw.Write(pcm);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                DataConcentrator.Logging.Logger.Log("SoundGenerateError", ex.Message);
            }
        }

        private void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
