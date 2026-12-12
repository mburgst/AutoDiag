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
Assert(Full(Scenario.Healthy).Results.Single(x=>x.Id=="off") is {Before:true,During:false},"OFF signal direction");
Assert(CruiseAnalysis.Evaluate(Full(Scenario.ResumeFault).Report()).Hypotheses.Any(x=>x.Category=="Schalter / Signalpfad"),"Structured hypothesis");
Assert(CruiseAnalysis.Evaluate(Full(Scenario.NoData).Report()).Hypotheses.Any(x=>x.Category=="Datenlücke"),"Missing evidence is explicit");
var temp=ObdMode01.Pids.Single(x=>x.Key=="coolant");var rpm=ObdMode01.Pids.Single(x=>x.Key=="rpm");var volts=ObdMode01.Pids.Single(x=>x.Key=="voltage");
Assert(ObdMode01.Decode(temp,new byte[]{0x41,0x05,130}).Value==90,"Coolant scaling");
Assert(ObdMode01.Decode(rpm,new byte[]{0x41,0x0C,0x1F,0x40}).Value==2000,"RPM scaling");
Assert(ObdMode01.Decode(volts,new byte[]{0x41,0x42,0x30,0xD4}).Value==12.5,"Voltage scaling");
Assert(ObdMode01.Decode(rpm,new byte[]{0x41,0x0C,0xFF}).Value is null,"Truncated frame rejected");
Assert(ObdMode01.Decode(temp,new byte[]{0x41,0x0D,130}).Quality=="invalid-response","Wrong PID rejected");
Assert(ObdMode01.Supports(0,new byte[]{0x41,0,8,0,0,1},5)&&ObdMode01.Supports(0,new byte[]{0x41,0,8,0,0,1},32)&&!ObdMode01.Supports(0,new byte[]{0x41,0,8,0,0,1},6),"PID bitmap bit ordering");
Assert(StandardObd.NativeMessageSize==4152,"Native message layout 04.04");
var demo=Telemetry.MakeDemo(120,true);Telemetry.Validate(demo);Assert(demo.Frames.Count==120&&demo.Frames[^1].Values.Single(x=>x.Id=="coolant").Value<70,"Synthetic cold scenario");
var tmp=Path.GetTempFileName();try{Telemetry.Save(demo,tmp);Assert(Telemetry.Load(tmp).Frames.Count==120,"Telemetry roundtrip");Telemetry.Csv(demo,tmp);Assert(File.ReadLines(tmp).Count()==1+120*ObdMode01.Pids.Count,"CSV row count");try{Telemetry.Validate(demo with{Source="obd-mode01-experimental"});throw new Exception("Source relabel accepted");}catch(InvalidDataException){Console.WriteLine("PASS: Synthetic data cannot be trivially relabelled");}}finally{File.Delete(tmp);}
Console.WriteLine("All v0.2 checks passed.");
