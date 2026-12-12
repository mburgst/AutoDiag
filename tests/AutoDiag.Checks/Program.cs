using AutoDiag.Core;
using AutoDiag.J2534;
void Assert(bool condition,string message){if(!condition)throw new Exception(message);Console.WriteLine("PASS: "+message);}
CruiseSession Full(Scenario s){var x=new CruiseSession(s);foreach(var step in CruiseSession.Steps)x.Capture(step.Id);return x;}
Assert(new CruiseSession(Scenario.Healthy).Results.All(x=>x.Observation==Observation.NotTested),"Initial state not tested");
Assert(Full(Scenario.Healthy).Results.All(x=>x.Observation==Observation.Changed),"Healthy demo changes");
Assert(Full(Scenario.ResumeFault).Results.Single(x=>x.Id=="resume").Observation==Observation.NoChange,"Resume no change");
Assert(Full(Scenario.BrakeStuck).Results.Single(x=>x.Id=="brake") is {Before:true,During:true},"Brake stuck active");
Assert(Full(Scenario.NoData).Results.All(x=>x.Observation==Observation.Missing),"Missing never reported as pass");
Assert(new CruiseSession(Scenario.Healthy).Report().Findings.Any(x=>x.Contains("unvollständig")),"Incomplete explicitly flagged");
var path=Path.GetTempFileName();try{ReportJson.Save(Full(Scenario.ResumeFault).Report(),path);var read=ReportJson.Load(path);Assert(read.Source=="simulation"&&read.Results.Count==8,"JSON round trip and source");File.WriteAllText(path,"{}");try{ReportJson.Load(path);throw new Exception("Invalid report accepted");}catch(InvalidDataException){Console.WriteLine("PASS: Invalid report rejected");}
File.WriteAllBytes(path,new byte[2]);Assert(Drivers.PeArchitecture(path)=="unbekannt","Malformed PE rejected");}finally{File.Delete(path);}
Console.WriteLine("All checks passed.");
