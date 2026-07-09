using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using DataConcentrator;

namespace ScadaGUI
{
    public static class ConfigurationExportImportService
    {
        public static void ExportConfiguration(string filePath)
        {
            var data = new ConfigurationDto();

            lock (ContextClass.DbLock)
            {
                foreach (var tag in ContextClass.Instance.Tags.ToList())
                    data.Tags.Add(TagDto.FromTag(tag));

                foreach (var alarm in ContextClass.Instance.Alarms.ToList())
                    data.Alarms.Add(AlarmDto.FromAlarm(alarm));
            }

            var serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(data);
            File.WriteAllText(filePath, json);

            DataConcentrator.Logging.Logger.Log("ExportConfiguration", filePath);
        }

        public static void ImportConfiguration(string filePath)
        {
            string json = File.ReadAllText(filePath);

            var serializer = new JavaScriptSerializer();
            var data = serializer.Deserialize<ConfigurationDto>(json);

            if (data == null)
                throw new Exception("Import fajl nije ispravan.");

            ValidateConfiguration(data);

            var analogInputs = ContextClass.Instance.AnalogInputs.ToList();
            var digitalInputs = ContextClass.Instance.DigitalInputs.ToList();

            foreach (var ai in analogInputs)
                ai.StopScan();

            foreach (var di in digitalInputs)
                di.StopScan();

            lock (ContextClass.DbLock)
            {

                ContextClass.Instance.ActivatedAlarms.RemoveRange(ContextClass.Instance.ActivatedAlarms.ToList());
                ContextClass.Instance.Alarms.RemoveRange(ContextClass.Instance.Alarms.ToList());
                ContextClass.Instance.Tags.RemoveRange(ContextClass.Instance.Tags.ToList());
                ContextClass.Instance.SaveChanges();

                foreach (var tagDto in data.Tags)
                    ContextClass.Instance.Tags.Add(tagDto.ToTag());

                ContextClass.Instance.SaveChanges();

                foreach (var alarmDto in data.Alarms)
                    ContextClass.Instance.Alarms.Add(alarmDto.ToAlarm());

                ContextClass.Instance.SaveChanges();
            }

            DataConcentrator.Logging.Logger.Log("ImportConfiguration", filePath);
        }

        private static void ValidateConfiguration(ConfigurationDto data)
        {
            if (data.Tags == null)
                throw new Exception("Import fajl ne sadrži tagove.");

            if (data.Alarms == null)
                throw new Exception("Import fajl ne sadrži alarme.");

            var duplicateTags = data.Tags
                .GroupBy(t => t.Name)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateTags.Any())
                throw new Exception("Import fajl sadrži duplirane tagove: " + string.Join(", ", duplicateTags));

            foreach (var tag in data.Tags)
            {
                if (string.IsNullOrWhiteSpace(tag.Name))
                    throw new Exception("Import fajl sadrži tag bez naziva.");

                if (string.IsNullOrWhiteSpace(tag.TagType))
                    throw new Exception("Tag " + tag.Name + " nema definisan tip.");

                if (tag.TagType != "AI" && tag.TagType != "AO" && tag.TagType != "DI" && tag.TagType != "DO")
                    throw new Exception("Tag " + tag.Name + " ima nepoznat tip: " + tag.TagType);
            }

            foreach (var alarm in data.Alarms)
            {
                if (string.IsNullOrWhiteSpace(alarm.TagName))
                    throw new Exception("Import fajl sadrži alarm bez taga.");

                bool tagExists = data.Tags.Any(t => t.Name == alarm.TagName && t.TagType == "AI");

                if (!tagExists)
                    throw new Exception("Alarm '" + alarm.Message + "' nije vezan za postojeći AI tag.");
            }
        }
    }

    public class ConfigurationDto
    {
        public List<TagDto> Tags { get; set; } = new List<TagDto>();
        public List<AlarmDto> Alarms { get; set; } = new List<AlarmDto>();
    }

    public class TagDto
    {
        public string TagType { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string IOAddress { get; set; }

        public double ScanTime { get; set; }
        public bool ScanEnabled { get; set; }

        public double LowLimit { get; set; }
        public double HighLimit { get; set; }
        public string Units { get; set; }

        public double Deadband { get; set; }
        public double Hysteresis { get; set; }

        public double AnalogInitialValue { get; set; }
        public bool DigitalInitialValue { get; set; }

        public static TagDto FromTag(Tag tag)
        {
            var dto = new TagDto
            {
                Name = tag.Name,
                Description = tag.Description,
                IOAddress = tag.IOAddress
            };

            if (tag is AnalogInput ai)
            {
                dto.TagType = "AI";
                dto.ScanTime = ai.ScanTime;
                dto.ScanEnabled = ai.ScanEnabled;
                dto.LowLimit = ai.LowLimit;
                dto.HighLimit = ai.HighLimit;
                dto.Units = ai.Units;
                dto.Deadband = ai.Deadband;
                dto.Hysteresis = ai.Hysteresis;
            }
            else if (tag is AnalogOutput ao)
            {
                dto.TagType = "AO";
                dto.LowLimit = ao.LowLimit;
                dto.HighLimit = ao.HighLimit;
                dto.Units = ao.Units;
                dto.AnalogInitialValue = ao.InitialValue;
            }
            else if (tag is DigitalInput di)
            {
                dto.TagType = "DI";
                dto.ScanTime = di.ScanTime;
                dto.ScanEnabled = di.ScanEnabled;
            }
            else if (tag is DigitalOutput dout)
            {
                dto.TagType = "DO";
                dto.DigitalInitialValue = dout.InitialValue;
            }

            return dto;
        }

        public Tag ToTag()
        {
            switch (TagType)
            {
                case "AI":
                    return new AnalogInput
                    {
                        Name = Name,
                        Description = Description,
                        IOAddress = IOAddress,
                        ScanTime = ScanTime,
                        ScanEnabled = ScanEnabled,
                        LowLimit = LowLimit,
                        HighLimit = HighLimit,
                        Units = Units,
                        Deadband = Deadband,
                        Hysteresis = Hysteresis
                    };

                case "AO":
                    return new AnalogOutput
                    {
                        Name = Name,
                        Description = Description,
                        IOAddress = IOAddress,
                        LowLimit = LowLimit,
                        HighLimit = HighLimit,
                        Units = Units,
                        InitialValue = AnalogInitialValue
                    };

                case "DI":
                    return new DigitalInput
                    {
                        Name = Name,
                        Description = Description,
                        IOAddress = IOAddress,
                        ScanTime = ScanTime,
                        ScanEnabled = ScanEnabled
                    };

                case "DO":
                    return new DigitalOutput
                    {
                        Name = Name,
                        Description = Description,
                        IOAddress = IOAddress,
                        InitialValue = DigitalInitialValue
                    };

                default:
                    throw new Exception("Nepoznat tip taga: " + TagType);
            }
        }
    }

    public class AlarmDto
    {
        public string TagName { get; set; }
        public double LimitValue { get; set; }
        public string Direction { get; set; }
        public string Message { get; set; }

        public static AlarmDto FromAlarm(Alarm alarm)
        {
            return new AlarmDto
            {
                TagName = alarm.TagName,
                LimitValue = alarm.LimitValue,
                Direction = alarm.Direction.ToString(),
                Message = alarm.Message
            };
        }

        public Alarm ToAlarm()
        {
            return new Alarm
            {
                TagName = TagName,
                LimitValue = LimitValue,
                Direction = (AlarmDirection)Enum.Parse(typeof(AlarmDirection), Direction),
                Message = Message,
                State = AlarmState.Inactive
            };
        }
    }
}