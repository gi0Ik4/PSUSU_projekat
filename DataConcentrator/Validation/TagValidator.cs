using System.Collections.Generic;
using System.Linq;

namespace DataConcentrator.Validation
{
    /// <summary>Rezultat validacije - lista kljuceva gresaka (GUI ih prevodi preko LocalizationManager-a).</summary>
    public class ValidationResult
    {
        public List<string> ErrorKeys { get; } = new List<string>();
        public bool IsValid => ErrorKeys.Count == 0;
    }

    /// <summary>
    /// Validira unete vrednosti. Kako svaki tip taga ima svoju klasu (AnalogInput, AnalogOutput,
    /// DigitalInput, DigitalOutput), nasledjivanje samo po sebi sprecava unos polja koja ne pripadaju
    /// datom tipu - ovde se proverava samo ono sto nasledjivanje ne moze da obezbedi: obavezna
    /// polja, jedinstvenost imena i logicka ispravnost.
    /// </summary>
    public static class TagValidator
    {
        public static ValidationResult ValidateCommon(string name, string ioAddress, IEnumerable<string> existingNames)
        {
            var result = new ValidationResult();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(ioAddress))
                result.ErrorKeys.Add("ErrorRequiredField");

            if (existingNames.Contains(name))
                result.ErrorKeys.Add("ErrorDuplicateName");

            return result;
        }

        public static ValidationResult ValidateLimits(double low, double high)
        {
            var result = new ValidationResult();
            if (low >= high)
                result.ErrorKeys.Add("ErrorLowGreaterThanHigh");
            return result;
        }

        public static ValidationResult ValidateAlarm(string tagName, IEnumerable<string> existingAnalogInputNames, string message)
        {
            var result = new ValidationResult();

            if (string.IsNullOrWhiteSpace(tagName) || string.IsNullOrWhiteSpace(message))
                result.ErrorKeys.Add("ErrorRequiredField");

            if (!existingAnalogInputNames.Contains(tagName))
                result.ErrorKeys.Add("ErrorAlarmOnlyOnAI");

            return result;
        }
    }
}
