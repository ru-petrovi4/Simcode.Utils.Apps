using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using Microsoft.Extensions.Logging;
using Ssz.Utils;
using Ssz.Utils.Logging;


namespace DeltaSim.Utils.ExperionConfigImporter
{
    internal static class PntImporter
    {
        internal static void ProcessDirectory(DirectoryInfo directoryInfo)
        {
            List<List<string?>> resultAnalog = new();
            List<List<string?>> resultDiscrete = new();

            resultAnalog.Add(new List<string?>
                            {
                                @"TAG",
                                @"TYPE",
                                @"DESC",
                                @"AREA",
                                @"EUDESC",
                                @"PVEUHI",
                                @"PVEULO"                                
                            });

            resultDiscrete.Add(new List<string?>
                            {
                                @"TAG",
                                @"TYPE",
                                @"DESC",
                                @"AREA",
                                @"DefautAction"
                            });

            var masks = new[] { "*.pnt" };
            var fileInfos = masks.SelectMany(directoryInfo.EnumerateFiles);
            foreach (var fi in fileInfos)
            {
                ProcessFile(fi, resultAnalog, resultDiscrete);
            }

            CsvHelper.SaveCsvFile(Path.Combine(directoryInfo.FullName, "!ExportAnalog.csv"), resultAnalog);
            CsvHelper.SaveCsvFile(Path.Combine(directoryInfo.FullName, "!ExportDiscrete.csv"), resultDiscrete);
        }

        private static void ProcessFile(FileInfo fi, List<List<string?>> resultAnalog, List<List<string?>> resultDiscrete)
        {            
            var startTime = DateTime.Now;
            List<string> tagsConditionsStr = new List<string>();            
            try
            {
                List<SCADA_Tag> readedTags = new List<SCADA_Tag>();
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

                using (var reader = new StreamReader(fi.OpenRead(), Encoding.GetEncoding("windows-1251") /*.Unicode*/, true))
                {
                    //loggersSet.WrapperUserFriendlyLogger.LogInformation( $"Импортрование файла {fileName} началось.");

                    SCADA_Tag? currentTag = null;
                    bool isNewItem = true;
                    string[] param = new string[4];
                    string[] paramNames = SCADA_Tag.ProcessedParamsStr.Split(',');
                    string line;


                    while (!reader.EndOfStream)
                    {
                        line = (reader.ReadLine()?.Replace('\t', ' ') ?? @"").Trim();
                        if (line.Length > 3)
                        {
                            var s = line.Substring(0, 4);
                            if (s.Equals("ADD "))
                            {
                                isNewItem = false;
                                currentTag = new SCADA_Tag(line);
                                readedTags.Add(currentTag);

                                while (!reader.EndOfStream && !isNewItem)
                                {
                                    line = reader.ReadLine()?.Replace('\t', ' ').Trim() ?? string.Empty;
                                    if (line.Length == 0)
                                        continue;
                                    if (line.Equals("&"))
                                    {
                                        isNewItem = true;
                                        currentTag = null;
                                        break;
                                    }
                                    if (SCADA_Tag.TryParseLine(line, 3, ref param))
                                    {
                                        if (currentTag is null)
                                        {
                                        }
                                        else
                                            currentTag.AddParam(param[0], param[2]);
                                    }
                                }

                            }
                            else if (s.Equals("&"))
                            {
                                isNewItem = true;
                                currentTag = null;
                            }
                        }
                    }
                } // reading done

                if (readedTags.Count > 0) 
                {
                    foreach (var tagSCADA in readedTags)
                    {
                       tagSCADA.GetParameters(resultAnalog, resultDiscrete);                        
                    }
                }
                // Export to csv
                //StoreTagConditions(tagsConditionsStr, loggersSet);
            }
            catch (Exception)
            {
                //loggersSet.WrapperUserFriendlyLogger.LogError(ex, Properties.Resources.ErrorGeneral);
                throw;
            }
            TimeSpan ts = DateTime.Now - startTime;
            var ms = ts.Milliseconds;
            //loggersSet.WrapperUserFriendlyLogger.LogInformation($"Импортрование файла {fileName} завершено. Обработано {tagsCount} тэгов, {tagsParametersCount} параметров. Затрачено {ms} миллисекунд.");
        }
        
        private static void StoreTagConditions(List<string> conditionsStr, ILoggersSet loggersSet)
        {
#if TRACECOND
            if (conditionsStr.Count > 0)
            {
                try
                {
                    var FileName = "C:\\ProgramDataDirectory_CentralServer\\Export\\TagsConditionsExport.csv";
                    File.WriteAllLines(FileName, conditionsStr, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    //loggersSet.WrapperUserFriendlyLogger.LogWarning(ex, Properties.Resources.ErrorGeneral);
                }
            }
#endif            
        }


        private class SCADA_Tag
        {
            public struct AlarmLimit
            {
                public void set(int aT, string bound, int priority)
                {
                    AlarmTp = aT; Bound = bound; Priority = priority;
                }
                public int AlarmTp;
                public string Bound;
                public int Priority;
            }
            public class Condition
            {
                public string? AeCondition = null;
                public string? DaCondition = null;
                public string? SymbolToDisplay = null;
                public bool CanBeCause = true;
                public bool CanBeEffect = true;
                public string? ConditionCategory = null;
            }

            public string Tag = string.Empty;
            public string Descr = string.Empty;
            public string Tp = string.Empty;
            public string TagPrefix =string.Empty;
            public string TagSuffix = string.Empty;
            public string TagNumber = string.Empty;

            public SCADA_Tag(string lineOfPntFile)
            {
                string[] param = new string[4];
                if (TryParseLine(lineOfPntFile, 4, ref param))
                {
                    Tag = param[1];
                    Tp = param[2];
                    Descr = param[3];
                }
                _init();
            }
            public void AddParam(string paramName, string paramValue)
            {
                if (_processedParams.Contains(paramName))
                    if (paramName.Equals("ENTNAM"))
                    {   // add enterprise name only if it different with tag name
                        if (!Tag.Equals(paramValue))
                            _parameters.Add(paramName, paramValue);
                    }
                    else
                        _parameters.Add(paramName, paramValue);
            }


            public Condition[] GetTagConditions()
            {
                List<Condition> conditions = new List<Condition>();
                string  stage = string.Empty;
                int     i=0;
                try
                {
                    if (Tp.Equals("STA00000"))
                    {
                        var tagPrfx = TagPrefix;
                        stage = "GetTagConditions.NumOfStates";
                        int numOfStates = _getNumOfStates();
                        stage = "GetTagConditions.StatesAlarm";
                        var alarms = _getStatesAlarm();
                        stage = "GetTagConditions.StateNames";
                        var states = _getStateNames();
                        stage = "GetTagConditions.Target";
                        var targets = _getTarget();
                        int maxAlarm = -1, maxAlarmIndex = -1, maxAlarmCount = 0;
                        for (i = 0; i < 8; i++)
                            if (alarms[i] > maxAlarm)
                            {
                                maxAlarmCount = 1;
                                maxAlarmIndex = i;
                                maxAlarm = alarms[i];
                            }
                            else if (alarms[i] == maxAlarm)
                            {
                                maxAlarmCount++;
                            }
                        string defaultAction = string.Empty;
                        if (maxAlarmCount == 1 && maxAlarm >= 0)
                            defaultAction = states[maxAlarmIndex];
                        stage = "GetTagConditions.States";

                        for (i = 0; i < states.Length; i++)
                            if (alarms[i] >= 0)
                            {
                                conditions.Add(new Condition()
                                {
                                    SymbolToDisplay = states[i],
                                    AeCondition = $"{Tag}.ALARM|{states[i]}|*",
                                    CanBeEffect = false,
                                    ConditionCategory = $"State[{states[i]}]"
                                });
                                var s = states[i];
                                if ("ЗАКРЫТЬ,Закрыть,ЗАКРЫТА,ЗАКРЫТЫ".Contains(s))
                                    conditions.Add(new Condition()
                                    {
                                        SymbolToDisplay = "C",
                                        AeCondition = $"{Tag}.ALARM|{states[i]}|*",
                                        ConditionCategory = $"Actuator[CLOSE]:"
                                    });
                                else if ("ОТКРЫТЬ,Открыть,ОТКРЫТА".Contains(s))
                                    conditions.Add(new Condition()
                                    {
                                        SymbolToDisplay = "O",
                                        AeCondition = $"{Tag}.ALARM|{states[i]}|*",
                                        ConditionCategory = $"Actuator[OPEN]:"
                                    });
                                else if ("ПУСК,ВКЛ,ВКЛЮЧЕН,ВКЛЮЧИТЬ".Contains(s))
                                    conditions.Add(new Condition()
                                    {
                                        SymbolToDisplay = "R",
                                        AeCondition = $"{Tag}.ALARM|{states[i]}|*",
                                        ConditionCategory = $"Actuator[ON]:"
                                    });
                                else if("".Contains(tagPrfx))
                                if ("СТОП,ОТКЛ.,ВКЛЮЧЕН,АВАР.ОСТ.,АВАР.ОТК,АВР.ОТК.АВР.ОСТ.,АВР.СТОП,ОТКЛЮЧЕН".Contains(s))
                                        conditions.Add(new Condition()
                                    {
                                            SymbolToDisplay = "S",
                                            AeCondition = $"{Tag}.ALARM|{states[i]}|*",
                                            ConditionCategory = $"Actuator[OFF]:",
                                    });
                            }
                        else
                            {
                                // DA value
                                conditions.Add(new Condition()
                                {
                                    SymbolToDisplay = states[i],
                                    DaCondition = $"{Tag}.FVFL[{i}]",
                                    CanBeEffect = false,
                                    ConditionCategory = $"State[{states[i]}]"
                                });
                            }
                        // Default action
                        if (!string.IsNullOrEmpty(defaultAction))
                            conditions.Add(new Condition()
                            {
                                SymbolToDisplay = "",   // Default
                                AeCondition = $"{Tag}.ALARM|{defaultAction}|*",
                                ConditionCategory = $"Default"
                            });
                    }
                    else if (Tp.Equals("ANA00000"))
                    {
                        stage = "GetTagConditions.StatesAlarm";

                        var alarms = _getAnalogAlarm();
                        var alarmLimits = _getAnalogAlarmLimits();
                        var conditionList = ConditionStr.Split(",");

                        // standard 8 alarms 
                        for (i = 1; i <= 8; i++)
                        {
                            if (alarmLimits[i].AlarmTp > 0)
                            {
                                if (conditionList.Length > alarmLimits[i].AlarmTp)
                                {
                                    var sCond = conditionList[alarmLimits[i].AlarmTp];
                                    if (sCond.Length > 0)
                                        conditions.Add(new Condition()
                                        {
                                            SymbolToDisplay = $"{sCond}",
                                            AeCondition = $"{Tag}.{sCond}|*|*",
                                            //ConditionCategory = $"State[{states[i]}]"
                                            CanBeEffect = false,
                                        });
                                }
                            }
                        }
                    }
                }
                catch (IndexOutOfRangeException)
                {
                    Console.WriteLine($"IndexOutOfRangeException during processing tag data [{Tag}].{stage}[{i}]");
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error during processing tag data [{Tag}].{stage}", ex);
                }
                return conditions.ToArray();
            }

            public void GetParameters(List<List<string?>> resultAnalog, List<List<string?>> resultDiscrete)
            {                
                string stage;
                //"TargetState3,TargetState2,TargetState1,TargetState0,StatusNumStates,NumOutputStates,DescriptorState7,DescriptorState6,DescriptorState5,DescriptorState4,DescriptorState3,DescriptorState2,DescriptorState1,DescriptorState0,AlarmTransitionEnable,AlarmSubPriorityState7,AlarmSubPriorityState6,AlarmSubPriorityState5,AlarmSubPriorityState4,AlarmSubPriorityState3,AlarmSubPriorityState2,AlarmSubPriorityState1,AlarmSubPriorityState0,AlarmPriorityState7,AlarmPriorityState6,AlarmPriorityState5,AlarmPriorityState4,AlarmPriorityState3,AlarmPriorityState2,AlarmPriorityState1,AlarmPriorityState0,AlarmEnableState7 AlarmEnableState6   AlarmEnableState5 AlarmEnableState4   AlarmEnableState3 AlarmEnableState2   AlarmEnableState1 AlarmEnableState0,EnterpriseName,NormalMode,ModeDisable,GroupNumber,ExternalChangeAlarmPV,ExternalChangeAlarmOP,ExternalChangeAlarmMD,ControlTimeout,AlarmSubPriorityControlFail,AlarmPriorityControlFail,AlarmMessageIndex,AlarmDisable,AreaCode,";
                if (Tp.Equals("STA00000"))
                {
                    stage = "GetParameters.NumOfStates";
                    int numOfStates = _getNumOfStates();
                    stage = "GetParameters.StatesAlarm";
                    var alarms = _getStatesAlarm();
                    stage = "GetParameters.StateNames";
                    var states = _getStateNames();
                    stage = "GetParameters.Target";
                    var targets = _getTarget();
                    int numOfOutputStates = 0;
                    foreach (var l in targets)
                        if (l >= 0) numOfOutputStates++;

                    int maxAlarm = -1, maxAlarmIndex = -1, maxAlarmCount = 0;
                    for (int i = 0; i < 8; i++)
                        if (alarms[i] > maxAlarm)
                        {
                            maxAlarmCount = 1;
                            maxAlarmIndex = i;
                            maxAlarm = alarms[i];
                        }
                        else if (alarms[i] == maxAlarm)
                        {
                            maxAlarmCount++;
                        }
                    string defaultAction = string.Empty;
                    if (maxAlarmCount == 1 && maxAlarm >= 0)
                        defaultAction = states[maxAlarmIndex];
                    stage = "GetParameters.States";
                    List<string> DescriptorStates = new();
                    for (int i = 0; i < states.Length; i++)
                    {
                        var s = states[i];
                        if (s.Length > 0)
                            DescriptorStates.Add(s);
                    }
                    string DefautAction = @"";
                    if (!string.IsNullOrEmpty(defaultAction))
                        DefautAction = defaultAction;
                    //tagParams.Add("StatusNumStates", numOfStates.ToString());
                    //tagParams.Add("NumOutputStates", numOfOutputStates.ToString());

                    string AREA = @"";
                    var AreaStr = string.Empty;
                    if(_parameters.TryGetValue( "AREA", out AreaStr))
                        AREA = AreaStr;

                    var list = new List<string?>
                            {
                                Tag,
                                Tp,
                                Descr,
                                AREA,
                                DefautAction
                            };

                    list.AddRange(DescriptorStates);

                    resultDiscrete.Add(list);

                }
                else if (Tp.Equals("ANA00000"))
                {
                    string EUDESC = @"";
                    string PVEUHI = @"";
                    string PVEULO = @"";
                    string AREA = @"";

                    //RangeLow RangeHigh LimitLowSP	LimitLowOP LimitHighSP LimitHighOP
                    stage = "GetParameters.Range";
                    string? v = string.Empty;
                    if (_parameters.TryGetValue("RANGE", out v))
                    {
                        var va = v.Split(' ');
                        if( va.Length >1 )
                        {
                            PVEULO = va[0];
                            PVEUHI = va[1];
                            if (va.Length > 2)
                                EUDESC = va[2];
                        }
                    }
                    var alarms = _getAnalogAlarm();
                    var alarmLimits = _getAnalogAlarmLimits();
                    var alartTypeList = AlarmTypeStr.Split(",");
                    var alarmPriorityStr = AlarmPriorityStr.Split(",");                    

                    var AreaStr = string.Empty;
                    if (_parameters.TryGetValue("AREA", out AreaStr))
                        AREA = AreaStr;

                    var list = new List<string?>
                            {
                                Tag,
                                Tp,
                                Descr,
                                AREA,
                                EUDESC,
                                PVEUHI,
                                PVEULO                                                              
                            };

                    // standard 8 alarms 
                    for (var i = 0; i < 8; i++)
                    {
                        if (alarmLimits[i].AlarmTp > 0)
                        {
                            string AlarmType = alartTypeList[alarmLimits[i].AlarmTp];
                            string AlarmPriority = alarmPriorityStr[alarmLimits[i].Priority];
                            string AlarmLimit = alarmLimits[i].Bound;
                            list.Add($"{AlarmType}={AlarmLimit}");
                        }
                    }

                    resultAnalog.Add(list);
                }                
            }

            /// <summary>
            /// TryParseLine - trying to parese parameters line with 3 (or possibly 4)  elements
            ///                 third element contain all remained part of string and possible can contain 4 parameter inside 3 separated by space sign
            /// </summary>
            /// <param name="line"> source string</param>
            /// <param name="paramsCount"> number of parameters to parse</param>
            /// <param name="param">string array with linght not less then 4 string elements</param>
            /// <returns></returns>
            public static bool TryParseLine(string line, int paramsCount, ref string[] param)
            {
                bool ok = false;
                //clear output parameters
                if (param.Length < paramsCount || paramsCount < 2)
                    throw new ArgumentException("Invalid argument passed to TryParseLine function.");

                Array.Clear(param);

                int pos;
                line = line.Trim();
                pos = line.IndexOf(' ');
                if (pos < 0)
                    return false;   // must be at least 2 parameters
                param[0] = line[..(pos)];
                line = line[(pos + 1)..].TrimStart();
                if (paramsCount == 2)
                {
                    param[1] = line;
                    return true;
                }
                pos = line.IndexOf(' ');
                if (pos < 0)
                    param[1] = line;
                else
                {
                    param[1] = line[..(pos)];
                    param[2] = line[(pos + 1)..].TrimStart();
                }
                if (paramsCount == 3)
                    return true;
                pos = param[2].IndexOf(' ');
                if (pos >= 0)
                {
                    param[3] = param[2][(pos + 1)..];
                    param[2] = param[2][..(pos)];
                }
                return true;
            }

            // static 
            public static string ProcessedParamsStr = "STATEDES,JNLONLY,RANGE,AREA,ALARM,ALMXCHG,ALMLIM1,ALMLIM2,ALMLIM3,ALMLIM4,ALMLIM5,ALMLIM6,ALMLIM7,ALMLIM8,ALMINH,TARGET,ENTNAM";
            public static string ConditionStr = ",,,,,,PVLO,PVHI,PVLL,PVHH,";
            public static string AlarmTypeStr = "None,RateOfChange,DeviationLow,DeviationHigh,TransmitterLow,TransmitterHigh,PVLow,PVHigh,PVLowLow,PVHighHigh,";
            public static string AlarmPriorityStr = "Journal,Low,High,Urgent,";
            public static string ParametersStr = "TargetState3,TargetState2,TargetState1,TargetState0,StatusNumStates,NumOutputStates,DescriptorState7,DescriptorState6,DescriptorState5,DescriptorState4,DescriptorState3,DescriptorState2,DescriptorState1,DescriptorState0,AlarmTransitionEnable,AlarmSubPriorityState7,AlarmSubPriorityState6,AlarmSubPriorityState5,AlarmSubPriorityState4,AlarmSubPriorityState3,AlarmSubPriorityState2,AlarmSubPriorityState1,AlarmSubPriorityState0,AlarmPriorityState7,AlarmPriorityState6,AlarmPriorityState5,AlarmPriorityState4,AlarmPriorityState3,AlarmPriorityState2,AlarmPriorityState1,AlarmPriorityState0,AlarmEnableState7 AlarmEnableState6   AlarmEnableState5 AlarmEnableState4   AlarmEnableState3 AlarmEnableState2   AlarmEnableState1 AlarmEnableState0,EnterpriseName,NormalMode,ModeDisable,GroupNumber,ExternalChangeAlarmPV,ExternalChangeAlarmOP,ExternalChangeAlarmMD,ControlTimeout,AlarmSubPriorityControlFail,AlarmPriorityControlFail,AlarmMessageIndex,AlarmDisable,AreaCode,RangeLow,RangeHigh,LimitLowSP,LimitLowOP";


            //"PVSOURCE,SPSOURCE,OPSOURCE,MDSOURCE,OPDESTIN,PARAM,PVDYNSCN,A1ONDLY,A1OFFDLY,S0ONDLY,S0OFFDLY,S1ONDLY,S1OFFDLY,MDDISABL"


            // private part
            private void _init()
            {
                TagPrefix = string.Empty;
                TagSuffix = string.Empty;
                TagNumber = string.Empty;

                int stage = 0;
                for (int i = 0; i < Tag.Length; i++)
                {
                    if (stage == 0 && Tag[i] < 'A')
                    {
                        TagPrefix = Tag[..i];
                        stage++;
                    }
                    if (stage == 1 && Tag[i] >= 'A')
                    {
                        TagNumber = Tag.Substring(TagPrefix.Length, i - TagPrefix.Length);
                        TagSuffix = Tag[i..];
                        stage++;
                        break; 
                    }
                }
                if(stage==1)
                    TagNumber = Tag[TagPrefix.Length..];

            }


            private string _getRange()
            {
                string? v = string.Empty;
                if (_parameters.TryGetValue("RANGE", out v))
                    return v;
                return string.Empty;
            }
            private int _getNumOfStates()
            {
                var rng = _getRange().Split(' ');
                return int.Parse(rng[1])+1;
            }
            private string[] _getStateNames()
            {
                string[] res = Array.Empty<string>();
                string? s = string.Empty;
                if (_parameters.TryGetValue("STATEDES", out s))
                    res = s.Split(' ');
                return res;
            }
            private int[] _getTarget()
            {
                var str = _parameters["TARGET"].Split(' ');
                int[] res = new int[str.Length];
                for (int i = 0; i < str.Length; i++)
                    res[i] = str[i][0] != 'F' ? int.Parse(str[i]) : -1;
                return res;
            }

            private int[] _getStatesAlarm()
            {
                int[] res = new int[11];
                var alarmsString = _parameters["ALARM"];
                var s = alarmsString.Split(' ');
                // control fail alarm
                if (!s[1][0].Equals('N'))
                    res[8] = int.Parse(s[1]);
                else
                    res[8] = -1;
                // Unreasonable value
                if (!s[0][0].Equals('N'))
                    res[9] = int.Parse(s[1]);
                else
                    res[9] = -1;
                // realarm on state transition
                if (!s[2][0].Equals('N'))
                    res[10] = -1; // TODO! set alarm priority
                else
                    res[10] = -1;
                // state alarms
                for (int i = 0; i < 8; i++)
                    if (!s[3][i].Equals('N'))
                        res[i] = s.Length > i + 4 ? int.Parse(s[i + 4]) : 0;
                    else
                        res[i] = -1;
                return res;
            }
            private int[] _getAnalogAlarm()
            {
                int[] res = new int[10];
                var alarmsString = _parameters["ALARM"];
                var s = alarmsString.Split(' ');
                // control fail alarm
                if (!s[1][0].Equals('N'))
                    res[8] = int.Parse(s[1]);
                else
                    res[8] = -1;
                // Unreasonable value
                if (!s[0][0].Equals('N'))
                    res[9] = int.Parse(s[1]);
                else
                    res[9] = -1;
                // alarms
                for (int i = 0; i < 8; i++)
                    if (!s[3][i].Equals('N'))
                        res[i] = s.Length > i + 4 ? int.Parse(s[i + 4]) : 0;
                    else
                        res[i] = -1;
                return res;
            }
            private AlarmLimit[] _getAnalogAlarmLimits()
            {
                AlarmLimit[] res = new AlarmLimit[10];

                for (int i = 0; i < 8; i++)
                {
                    var lim = string.Empty;
                    if (_parameters.TryGetValue("ALMLIM" + (i + 1).ToString(), out lim))
                    {
                        var sa = lim.Split(' ');
                        if (sa.Length > 2)
                            res[i].set(int.Parse(sa[1]), sa[0], int.Parse(sa[2]));
                    }
                }
                return res;
            }


            private string[] _processedParams = ProcessedParamsStr.Split(',');
            private Dictionary<string, string> _parameters = new Dictionary<string, string>();
        }
    }
}
