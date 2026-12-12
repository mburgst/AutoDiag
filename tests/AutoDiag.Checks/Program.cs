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
Assert(Workshop.Plans.Count==6&&Workshop.Get("cruise").Checks.Any(x=>x.Module=="16 / 01"),"Vehicle-specific plan catalog");
var matrix=SignalMatrix.Analyze(SignalMatrix.Template);
Assert(matrix.Source=="manual-unverified"&&matrix.Findings.All(f=>f.Result.Contains("unvollständig")||f.Result.Contains("Keine vollständigen")),"Empty matrix never yields good signal");
var testMatrix=SignalMatrix.Analyze("step;channel;before;during;after\nresume;16;0;1;0\nresume;01;0;0;0\noff;16;1;0;0\noff;01;1;0;0");
Assert(testMatrix.Findings.Single(f=>f.Step=="resume").Result.Contains("Motorwert unverändert"),"Compare steering and engine signal");
Assert(testMatrix.Findings.Single(f=>f.Step=="off").Result.Contains("wie erwartet"),"Latching OFF semantics");
var stuck=SignalMatrix.Analyze("step;channel;before;during;after\nbrake-pedal;01;1;1;1");
Assert(stuck.Findings.Single(x=>x.Step=="brake-pedal").Result.Contains("auffällig"),"Stuck brake is not a pass");
void Reject(Action a,string label){try{a();throw new Exception("Accepted: "+label);}catch(InvalidDataException){Console.WriteLine("PASS: "+label);}}
Reject(()=>SignalMatrix.Analyze("step;channel;before;during;after\nset;01;0;1;0\nset;01;0;1;0"),"Duplicate signal rejected");
Reject(()=>SignalMatrix.Analyze("step;channel;before;during;after\nset;01;0;2;0"),"Invalid bit rejected");
var dtcs=ObdFaults.ParseHex("43 02 04 20 01 33");Assert(dtcs.Codes.SequenceEqual(new[]{"P0420","P0133"})&&dtcs.Source=="offline-unverified","Mode03 CAN decoding");
Assert(ObdFaults.Decode(0xC1,0x23)=="U0123"&&ObdFaults.Decode(0x80,0x12)=="B0012"&&ObdFaults.Decode(0x40,0x12)=="C0012","DTC categories");
Assert(ObdFaults.ParseHex("43 00").Codes.Count==0,"Positive zero DTC response");
Reject(()=>ObdFaults.ParseHex("43 02 04 20"),"Truncated DTC reply rejected");
Reject(()=>ObdFaults.ParseHex("7F 03 21"),"Negative reply never zero faults");
Reject(()=>ObdFaults.ParseHex("43 01 00 00"),"Null DTC rejected");
var review=RecordingReview.Analyze(Telemetry.MakeDemo(601,true));Assert(review.Source=="simulation"&&review.DurationSeconds==600&&review.Observations.Any(x=>x.Contains("unter 75")),"Cold demo descriptive analysis");
var shortReview=RecordingReview.Analyze(Telemetry.MakeDemo(1));Assert(shortReview.Observations.Any(x=>x.Contains("zu kurz")),"Snapshot not sufficient for warm-up");
Assert(WorkshopHtml.Render("<x>","manual-unverified","<script>alert(1)</script>").Contains("&lt;script&gt;")&&!WorkshopHtml.Render("x","x","<script>").Contains("<script>"),"HTML injection escaped");
var ud=UdsEvidence.Dtcs("59 02 0F 12 34 56 89");Assert(ud.Records.Single().RawCode=="123456"&&ud.Records[0].SupportedSetFlags.SequenceEqual(new[]{"testFailed","confirmedDtc"})&&ud.Records[0].UnsupportedSetBits=="80","UDS status mask respects unsupported bits");
Reject(()=>UdsEvidence.Dtcs("59 02 FF 12 34"),"Truncated UDS DTC rejected");
Reject(()=>UdsEvidence.Dtcs("7F 19 78"),"UDS negative response rejected");
Assert(UdsEvidence.Identity("62 F1 89 30 30 31 32").PrintableAscii=="0012","Offline ECU identity ASCII preview");
Reject(()=>UdsEvidence.Identity("62 F1 90 30"),"VIN identifier excluded");
Assert(VehicleCatalog.Q5.Count==10&&VehicleCatalog.Q5.All(m=>m.CanRoute is null&&m.Status=="Nicht geprüft"),"Catalog does not imply installed modules or physical CAN routing");
Assert(UdsRead.Request(UdsReadOperation.PartNumber).SequenceEqual(new byte[]{0x22,0xF1,0x87}),"Named UDS part request");
Assert(UdsRead.Request(UdsReadOperation.FaultStatus).SequenceEqual(new byte[]{0x19,0x02,0xFF}),"Named UDS fault mask request");
foreach(var op in Enum.GetValues<UdsReadOperation>()) {
    Assert(UdsRead.Demo(op,"positive").Reply.Kind==UdsReplyKind.Positive,"UDS positive "+op);
    var denied=UdsRead.Demo(op,"unsupported");Assert(denied.Reply.Kind==UdsReplyKind.Negative&&denied.Faults is null&&denied.Identity is null&&denied.Source=="simulation","UDS denial stays distinct "+op);
    Assert(UdsRead.Demo(op,"pending").Reply.Kind==UdsReplyKind.Pending,"UDS pending "+op);
    Assert(UdsRead.Demo(op,"truncated").Reply.Kind==UdsReplyKind.Invalid,"UDS truncated "+op);
}
Assert(UdsRead.Offline(UdsReadOperation.PartNumber,"62 F1 88 30").Reply.Kind==UdsReplyKind.Unrelated,"Wrong DID not accepted");
Assert(UdsRead.Offline(UdsReadOperation.FaultStatus,"59 02 0F").Faults?.Records.Count==0,"Positive empty mask response distinguished from missing");
Assert(UdsRead.Offline(UdsReadOperation.FaultStatus,"7F 22 78").Reply.Kind==UdsReplyKind.Unrelated,"Wrong service pending ignored");
Assert(UdsRead.Offline(UdsReadOperation.FaultStatus,"59 02 FF 12").Reply.Kind==UdsReplyKind.Invalid,"Partial DTC record rejected");
Assert(EngineEnvelope.Extract(6,0,8,8,new byte[]{0,0,7,0xE8,0x62,0xF1,0x87,0x41})!.SequenceEqual(new byte[]{0x62,0xF1,0x87,0x41}),"ISO15765 normal receive envelope");
Assert(EngineEnvelope.Extract(6,2,8,8,new byte[]{0,0,7,0xE8,0x62,0xF1,0x87,0x41}) is null,"Start indication ignored");
Assert(EngineEnvelope.Extract(6,0,8,8,new byte[]{0,0,7,0xE9,0x62,0xF1,0x87,0x41}) is null,"Other responder ignored");
Reject(()=>EngineEnvelope.Extract(6,0,8,0,new byte[]{0,0,7,0xE8,0x62,0xF1,0x87,0x41}),"Ambiguous ExtraDataIndex rejected");
var fp=new EcuFingerprint("DEMO","DEMO-A","0001","synthetic");
var bitDef=new SignalDefinition("switch","Demo switch","bool",fp,"AA01",3,2,1,"big",false,1,0,2,"Original fixture","synthetic");
var signedDef=new SignalDefinition("temp","Demo temp","°C",fp,"AA02",4,2,2,"little",true,0.5,0,null,"Original fixture","synthetic");
var defs=new DefinitionCatalog("autodiag.definitions.v1",[bitDef,signedDef]);
Assert(MeasurementDefinitions.Decode(defs,"switch",fp,"AA0104") is {Value:1,Source:"simulation"},"Bit definition active");
Assert(MeasurementDefinitions.Decode(defs,"switch",fp,"AA0100").Value==0,"Bit definition inactive");
Assert(MeasurementDefinitions.Decode(defs,"temp",fp,"AA02FCFF").Value==-2,"Signed little endian scaling");
Assert(MeasurementDefinitions.Decode(defs,"temp",fp with{SoftwareVersion="0002"},"AA02FCFF") is {Value:null,Quality:"identity-mismatch"},"Wrong ECU version rejected");
Assert(MeasurementDefinitions.Decode(defs,"switch",fp,"AA0204").Value is null,"Wrong prefix rejected");
Assert(MeasurementDefinitions.Decode(defs,"switch",fp,"AA01").Value is null,"Wrong payload length rejected");
Reject(()=>MeasurementDefinitions.Validate(defs with{Signals=[bitDef,bitDef]}),"Duplicate definition rejected");
Reject(()=>MeasurementDefinitions.Validate(defs with{Signals=[bitDef with{Offset=3}]}),"Out of bounds definition rejected");
Reject(()=>MeasurementDefinitions.Validate(defs with{Signals=[bitDef with{Validation="unverified"}]}),"Synthetic fingerprint cannot be relabelled");
var manualDef=bitDef with{Ecu=new("16","NOT-A-REAL-ECU","0001","uds"),ResponsePrefixHex="62AAAA",PayloadBytes=4,Offset=3,Validation="unverified"};
Assert(MeasurementDefinitions.Decode(defs with{Signals=[manualDef]},"switch",manualDef.Ecu,"62AAAA04") is {Source:"manual-unverified",Quality:"unverified-definition",Value:1},"Manual definition never becomes live evidence");
TraceResult Trace(params TimedReply[] replies)=>OfflineUdsTrace.Evaluate(UdsReadOperation.PartNumber,new ScriptedReadTransport(replies));
Assert(Trace(new(0,"62F18841"),new(100,"7F2278"),new(200,"62F18741")) is {Outcome:"positive",Events.Count:3},"Trace ignores unrelated and handles pending");
Assert(Trace(new TimedReply(10,"7F2278")) is {Outcome:"no-final-response",Final:null},"Pending only is not positive");
Assert(Trace(new TimedReply(4001,"62F18741")) is {Outcome:"deadline-exceeded",Final:null},"Trace deadline");
Assert(Trace(Enumerable.Range(0,9).Select(i=>new TimedReply(i,"7F2278")).ToArray()).Outcome=="pending-limit","Trace pending budget");
Assert(Trace(new TimedReply(20,"7F2231")) is {Outcome:"negative",Final.Identity:null},"Negative trace has no identity");
Reject(()=>Trace(new(20,"7F2278"),new(10,"62F18741")),"Out of order trace rejected");
var comparison=TelemetryComparison.Compare(demo,"coolant","iat",60);
Assert(comparison is {DurationSeconds:60,PairedFrames:61,Source:"simulation"}&&comparison.MeanDifference.HasValue,"Same-unit comparison and time window");
Assert(TelemetryComparison.Compare(demo,"coolant","rpm").MeanDifference is null,"Unlike units never subtracted");
Assert(TelemetryComparison.Describe([],"coolant") is {Available:0,Last:null,LastAgeSeconds:null},"Empty series is missing");
var missingFrames=demo.Frames.Take(2).Select((f,i)=>f with{Values=f.Values.Select(v=>v.Id=="coolant"&&i==1?v with{Value=null}:v).ToArray()}).ToArray();
Assert(TelemetryComparison.Describe(missingFrames,"coolant") is {Available:1,LastAgeSeconds:1},"Stale sample age explicit");
var preset=new PlotPreset("autodiag.plot-preset.v1","coolant","rpm",60);
var presetFile=Path.GetTempFileName();try{PlotPresets.Save(preset,presetFile);Assert(PlotPresets.Load(presetFile)==preset,"Plot preset roundtrip");}finally{File.Delete(presetFile);}
Reject(()=>PlotPresets.Validate(preset with{Primary="unknown"}),"Unknown preset metric rejected");
Console.WriteLine("All v0.5 checks passed.");
