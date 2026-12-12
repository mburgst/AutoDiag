using AutoDiag.Core;
using AutoDiag.History;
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
var historyDir=Path.Combine(Path.GetTempPath(),"autodiag-checks-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(historyDir);
try{
    var db=Path.Combine(historyDir,"history.db");var hs=new HistoryStore(db);
    var q=hs.AddVehicle("PRIVATE-OWNER", "Audi Q5 8R", "2.0 TDI",2010,"Unknown");
    var other=hs.AddVehicle("Other", "Vehicle", "Unknown",2005,"Unknown");
    Assert(new HistoryStore(db).Vehicles().Count==2,"SQLite persistent profiles");
    var t1=Telemetry.MakeDemo(120,true);var t2=Telemetry.MakeDemo(120,false);
    t2=t2 with{Frames=t2.Frames.Select((f,i)=>f with{CapturedAt=t1.Frames[0].CapturedAt.AddDays(1).AddSeconds(i)}).ToArray()};
    var a=hs.Add(q.Id,"telemetry",ReportJson.Serialize(t1),"PRIVATE-NOTE",218000);
    var b=hs.Add(q.Id,"telemetry",ReportJson.Serialize(t2),"After",218100);
    var x=hs.Add(other.Id,"telemetry",ReportJson.Serialize(t2),"Other");
    Assert(new HistoryStore(db).Entries(q.Id).Select(i=>i.Id).SequenceEqual(new[]{b.Id,a.Id}),"History chronology and profile separation");
    Assert(hs.Get(a.Id).Item==a,"History entry persistence");
    Assert(hs.Compare(a.Id,b.Id).Kind=="telemetry","Before/after telemetry comparison");
    Reject(()=>hs.Compare(b.Id,a.Id),"Reversed chronology rejected");
    Reject(()=>hs.Compare(a.Id,x.Id),"Cross-profile comparison rejected");
    var realish=t2 with{Source="obd-mode01-experimental",Frames=t2.Frames.Select(f=>f with{Values=f.Values.Select(v=>v with{Quality="ok"}).ToArray()}).ToArray()};
    var c=hs.Add(q.Id,"telemetry",ReportJson.Serialize(realish),"Synthetic test of import boundary");
    Assert(c.Source=="unverified-obd-mode01","Imported OBD source remains unverified");
    Reject(()=>hs.Compare(a.Id,c.Id),"Simulation never compared to OBD import");
    var note=hs.Maintenance(q.Id,"PRIVATE-NOTE","Thermostat",218050);
    Reject(()=>hs.ShareSummary(note.Id),"Private maintenance excluded from support summary");
    var summary=ReportJson.Serialize(hs.ShareSummary(a.Id));
    Assert(!summary.Contains("PRIVATE")&&!summary.Contains(q.Id)&&!summary.Contains(a.Id)&&!summary.Contains("218000")&&!summary.Contains("capturedAt"),"Support summary excludes identifiers, notes, mileage, timestamps");
    var f1=ObdFaults.Parse(new byte[]{0x43,1,1,0x33},"obd-mode03-experimental","7E8");
    var f2=ObdFaults.Parse(new byte[]{0x43,0},"obd-mode03-experimental","7E8");
    var when=DateTimeOffset.UtcNow.AddDays(-1);
    Reject(()=>hs.Add(q.Id,"faults",ReportJson.Serialize(f1),"Missing time"),"Fault import requires capture timestamp");
    var d1=hs.Add(q.Id,"faults",ReportJson.Serialize(f1),"Before",captured:when);
    var d2=hs.Add(q.Id,"faults",ReportJson.Serialize(f2),"After",captured:when.AddHours(1));
    Assert(ReportJson.Serialize(hs.Compare(d1.Id,d2.Id)).Contains("notReportedInLaterResponse"),"Positive DTC responses compare without repair assertion");
    var fcHistory=HistoryFaultCases.Create(hs,d1.Id,d2.Id);
    Assert(fcHistory.Source=="manual-unverified"&&FaultCases.Review(fcHistory).Comparison!.NotReportedLater.SequenceEqual(new[]{"P0133"}),"History fault-case preserves source and code difference");
    Reject(()=>HistoryFaultCases.Create(hs,d2.Id,d1.Id),"Reversed fault history rejected");
    Reject(()=>HistoryFaultCases.Create(hs,a.Id,d2.Id),"Non-DTC history rejected");
    var otherDtc=hs.Add(other.Id,"faults",ReportJson.Serialize(f2),"Other",captured:when.AddHours(1));
    Reject(()=>HistoryFaultCases.Create(hs,d1.Id,otherDtc.Id),"Cross-profile fault-case rejected");
    Reject(()=>hs.Add(q.Id,"faults",ReportJson.Serialize(f2 with{Status="timeout"}),"Failed",captured:when),"Failed DTC request never stored as empty list");
    Reject(()=>hs.Add(q.Id,"faults",ReportJson.Serialize(f1 with{Codes=[]}),"Inconsistent",captured:when),"DTC payload mismatch rejected");
    Assert(HistoryStore.ParseCapture("2026-12-12T10:00:00+01:00").Offset==TimeSpan.FromHours(1),"Offset parsed");
    Reject(()=>HistoryStore.ParseCapture("2026-12-12T10:00:00"),"Timestamp without timezone rejected");
    var export=Path.Combine(historyDir,"export.json");HistoryStore.WriteNew(export,hs.Get(a.Id).Payload);
    Assert(hs.Import(other.Id,"telemetry",export,"Imported").Source=="simulation","Private payload export/import retains source");
    try{HistoryStore.WriteNew(export,"replacement");throw new Exception("Overwrite accepted");}catch(IOException){Console.WriteLine("PASS: Export never overwrites");}
    try{hs.DeleteVehicle(q.Id);throw new Exception("Profile with entries deleted");}catch(Microsoft.Data.Sqlite.SqliteException){Console.WriteLine("PASS: Profile deletion restricted");}
    Assert(hs.DeleteEntry(note.Id)&&!hs.Entries(q.Id).Any(i=>i.Id==note.Id),"Explicit entry deletion");
}finally{Directory.Delete(historyDir,true);}
Console.WriteLine("All v0.6 checks passed.");

// v0.7 deterministic agent; no adapter calls.
const string header="step;channel;before;during;after\n";
var transferAgent=AdaptiveDiagnosis.Cruise(header+"resume;16;0;1;0\nresume;01;0;0;0","automatic");
Assert(transferAgent.NextStep?.Id=="transfer-resume"&&transferAgent.Source=="manual-unverified","Agent prioritizes observed transfer mismatch over missing signals");
Assert(transferAgent.Evidence.Single(x=>x.Id=="clutch.01").State==EvidenceState.NotApplicable&&!transferAgent.Suggestions.Any(x=>x.Id=="collect-clutch"),"Automatic excludes clutch pedal");
var bothAgent=AdaptiveDiagnosis.Cruise(header+"resume;16;0;0;0\nresume;01;0;0;0","manual");
Assert(bothAgent.NextStep?.Id=="lever-resume","Two unchanged channels select signal-origin verification");
var brakeAgent=AdaptiveDiagnosis.Cruise(header+"resume;16;0;1;0\nresume;01;0;0;0\nbrake-pedal;01;1;1;1","manual");
Assert(brakeAgent.NextStep?.Id=="verify-brake-pedal","Pedal verification precedes lever investigation");
var unknownAgent=AdaptiveDiagnosis.Cruise(SignalMatrix.Template);
Assert(unknownAgent.NextStep?.Id=="gearbox"&&unknownAgent.Evidence.All(x=>x.State==EvidenceState.Missing),"Missing evidence remains missing, gearbox requested");
var partialAgent=AdaptiveDiagnosis.Cruise(header+"set;16;0;1;0","automatic");
Assert(!partialAgent.Suggestions.Any(x=>x.Id=="transfer-set")&&partialAgent.Suggestions.Any(x=>x.Id=="collect-set"),"Missing receiving signal is not a transfer failure");
Assert(AdaptiveDiagnosis.Cruise(header+"on;16;0;1;1\noff;16;1;0;0","automatic").Evidence.Where(x=>x.Id is "on.16" or "off.16").All(x=>x.State==EvidenceState.Expected),"Latched switches use distinct expected transitions");
Reject(()=>AdaptiveDiagnosis.Cruise(SignalMatrix.Template,"wrong"),"Unknown gearbox value rejected");
Assert(AdaptiveDiagnosis.CruiseDemo(Full(Scenario.ResumeFault).Report()).NextStep?.Id=="demo-verify-resume","Demo fault prioritized and never promoted to manual");
var demoAgent=AdaptiveDiagnosis.TelemetryReview("coolant",Telemetry.MakeDemo(120));
Assert(demoAgent.Source=="simulation"&&demoAgent.Suggestions.All(x=>x.Action.StartsWith("Nur als Demo-Prüfplan")),"Demo telemetry suggestions explicitly synthetic");
var snapshotAgent=AdaptiveDiagnosis.TelemetryReview("battery",Telemetry.MakeDemo(1));
Assert(snapshotAgent.NextStep?.Id=="time-series","One sample cannot become a trend");
Reject(()=>AdaptiveDiagnosis.TelemetryReview("battery",Telemetry.MakeDemo(1),"cold-start"),"Incompatible operating context rejected");
var descending=Telemetry.MakeDemo(2);var agentFrameFirst=descending.Frames[0];var agentFrameLast=descending.Frames[1];
agentFrameFirst=agentFrameFirst with{Values=agentFrameFirst.Values.Select(v=>v.Id=="coolant"?v with{Value=90}:v).ToArray()};
agentFrameLast=agentFrameLast with{Values=agentFrameLast.Values.Select(v=>v.Id=="coolant"?v with{Value=80}:v).ToArray()};
descending=descending with{Frames=[agentFrameFirst,agentFrameLast]};
Assert(AdaptiveDiagnosis.TelemetryReview("coolant",descending,"warm-engine").NextStep?.Id=="warm-drop","Reported warm context plus falling endpoints chooses trend verification");
Assert(AdaptiveDiagnosis.TelemetryReview("coolant",descending,"unknown").NextStep?.Id=="cold-context","Same data without context asks for context");
var emptyFault=ObdFaults.ParseHex("43 00") with{Source="obd-mode03-experimental",Responder="7E8"};
Assert(AdaptiveDiagnosis.Faults(emptyFault).NextStep?.Id=="oem-scan","Positive empty standard DTC list never ends diagnosis");
Reject(()=>AdaptiveDiagnosis.Faults(emptyFault with{Status="timeout"}),"Failed DTC capture cannot become positive evidence");
var agentDir=Path.Combine(Path.GetTempPath(),"autodiag-agent-"+Guid.NewGuid().ToString("N"));
try{
    var store=new HistoryStore(Path.Combine(agentDir,"history.db"));var profile=store.AddVehicle("Demo","Q5","unknown",2010,"unknown");
    var entry=store.Add(profile.Id,"telemetry",ReportJson.Serialize(descending),"Demo");
    var historical=HistoryAdvice.Review(store,entry.Id,"coolant");
    Assert(historical.Historical&&historical.EntryId==entry.Id&&historical.Report.Source=="simulation","Historical agent preserves capture context and source");
    Reject(()=>HistoryAdvice.Review(store,entry.Id,"cruise"),"Historical topic mismatch rejected");
}finally{if(Directory.Exists(agentDir))Directory.Delete(agentDir,true);}
var routeDemo=RouteCheck.Interpret(Convert.FromHexString("410008000001"),"offline-unverified");
Assert(routeDemo.Outcome=="positive"&&routeDemo.SupportedPids.SequenceEqual(new[]{"05","20"})&&!RouteCheck.IsPositive(routeDemo),"Offline PID bitmap never unlocks live GUI");
Assert(RouteCheck.IsPositive(routeDemo with{Source="obd-route-experimental"}),"Positive candidate route validated");
Assert(!RouteCheck.IsPositive(routeDemo with{Source="obd-route-experimental",ResponseHex="4100FFFF"}),"Truncated candidate cannot unlock");
Assert(RouteCheck.Interpret(null,"offline-unverified").Outcome=="no-final-response","No reply not a negative result");
Assert(RouteCheck.Interpret(Convert.FromHexString("7F0131"),"offline-unverified").Outcome=="negative","Negative reply separated");
Assert(RouteCheck.Interpret(Convert.FromHexString("7F0178"),"offline-unverified").Outcome=="pending","Pending separated");
Assert(RouteCheck.Interpret(Convert.FromHexString("4100FF"),"offline-unverified").Outcome=="invalid","Invalid bitmap separated");
var invalidDriverFile=Path.GetTempFileName();try{
    File.WriteAllBytes(invalidDriverFile,[0x4D,0x5A]);
    var badDriver=new Driver("fixture","fixture","fixture","Registry32","04.04",invalidDriverFile,true,"x86");
    Assert(!DriverInspection.Inspect(badDriver).Candidate,"Malformed DLL cannot pass static inspection");
    Assert(!DriverInspection.Inspect(badDriver with{LibraryPath="relative.dll"}).Candidate,"Relative DLL path rejected");
}finally{File.Delete(invalidDriverFile);}
Console.WriteLine("All v0.8 checks passed.");

// v0.9: offline backup/restore and minimal operational metadata.
var backupDir=Path.Combine(Path.GetTempPath(),"autodiag-backup-check-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(backupDir);
try{
    var db=Path.Combine(backupDir,"history.db");var hs9=new HistoryStore(db);
    var v9=hs9.AddVehicle("private-name","Q5","TDI",2010,"unknown");
    var n9=hs9.Maintenance(v9.Id,"private-note","note",218000);
    var bk=Path.Combine(backupDir,"snapshot.db");var receipt=HistoryBackup.Copy(db,bk);
    Assert(receipt.Bytes>0&&receipt.Sha256.Length==64&&HistoryBackup.Verify(bk).Integrity=="ok","Verified backup with hash");
    Assert(hs9.DeleteEntry(n9.Id)&&Directory.GetFiles(Path.Combine(backupDir,"backups"),"*.db").Length==1,"Automatic pre-delete backup");
    var restored=Path.Combine(backupDir,"restored.db");HistoryBackup.Copy(bk,restored);
    Assert(new HistoryStore(restored).Get(n9.Id).Payload.Contains("private-note"),"Restore into new DB preserves old entry");
    try{HistoryBackup.Copy(bk,db);throw new Exception("Existing DB overwritten");}catch(IOException){Console.WriteLine("PASS: Existing DB cannot be overwritten");}
    var bad=Path.Combine(backupDir,"bad.db");File.WriteAllText(bad,"not sqlite");
    try{HistoryBackup.Copy(bad,Path.Combine(backupDir,"bad-copy.db"));throw new Exception("Corrupt DB accepted");}catch(Microsoft.Data.Sqlite.SqliteException){Console.WriteLine("PASS: Corrupt backup rejected");}
    Assert(!File.Exists(Path.Combine(backupDir,"bad-copy.db")),"Corrupt backup never published");
    var logs=Path.Combine(backupDir,"logs");Assert(OperationalLog.Append(logs,OperationCategory.AdapterProbe,OperationOutcome.TimedOut,42),"Operational metadata written");
    var log=File.ReadAllText(Directory.GetFiles(logs).Single());using var doc9=System.Text.Json.JsonDocument.Parse(log);
    Assert(doc9.RootElement.EnumerateObject().Count()==5&&!log.Contains("private-name")&&!log.Contains("private-note"),"Strict operational metadata fields");
}finally{Directory.Delete(backupDir,true);}
Console.WriteLine("All v0.9 offline checks passed.");

// v0.9.1: original synthetic offline protocol fixtures, not OEM definitions.
Assert(KwpOffline.Decode("local",6,"61 06 AA BB").RecordHex=="AABB","KWP local payload retained without invented scaling");
Assert(KwpOffline.Decode("identity",0x91,"5A 44").Outcome=="positive-option-unverified","KWP identity option cannot be inferred");
Assert(KwpOffline.Decode("local",6,"61 07 AA").Outcome=="unrelated","KWP wrong identifier");
Assert(KwpOffline.Decode("local",6,"7F 21 78").Outcome=="pending","KWP pending distinct");
Assert(KwpOffline.Decode("local",6,"7F 21 31").NegativeCode==0x31,"KWP negative response");
Assert(KwpOffline.Decode("local",6,"61 06").Outcome=="invalid","KWP truncated");
Assert(Tp20Offline.Decode("1A 00 04 61 06 AA BB") is {Outcome:"assembled",PayloadHex:"6106AABB",NextSequence:11},"TP2 single segment");
Assert(Tp20Offline.Decode("2F 00 07 61 06 AA BB CC\n10 DD EE") is {Outcome:"assembled",PayloadHex:"6106AABBCCDDEE",NextSequence:1},"TP2 sequence rollover");
Assert(Tp20Offline.Decode("2F 00 07 61 06 AA BB CC\n11 DD EE").Outcome=="sequence-error","TP2 sequence mismatch");
Assert(Tp20Offline.Decode("2F 00 07 61 06 AA BB CC").Outcome=="incomplete","TP2 incomplete");
Assert(Tp20Offline.Decode("10 00 05 61 06 AA BB").Outcome=="length-error","TP2 premature final");
Assert(Tp20Offline.Decode("10 00 03 61 06 AA BB").Outcome=="length-error","TP2 oversized final");
Assert(Tp20Offline.Decode("B1").Outcome=="unsupported-control-frame","TP2 ACK not misread as data");
Assert(Tp20Offline.Decode("10 00 03 61 06 AA\n11 00 01 44").Outcome=="length-error","TP2 two messages rejected");
Assert(FreezeFrameOffline.Decode(2,0,"42 02 00 01 28").TriggerCode=="P0128","Freeze frame trigger code");
Assert(FreezeFrameOffline.Decode(2,0,"42 02 00 00 00").Outcome=="no-stored-frame-indicated","Freeze frame no frame distinct");
Assert(FreezeFrameOffline.Decode(5,0,"42 05 00 82") is {Source:"offline-unverified",Measurement.Value:90,Measurement.Quality:"offline-unverified"},"Freeze frame coolant value");
Assert(FreezeFrameOffline.Decode(0x0C,0,"42 0C 00 1F 40").Measurement?.Value==2000,"Freeze frame rpm");
Assert(FreezeFrameOffline.Decode(5,0,"42 05 01 82").Outcome=="unrelated","Freeze frame wrong index");
Assert(FreezeFrameOffline.Decode(5,0,"42 05 00").Outcome=="invalid","Freeze frame truncated");
Assert(FreezeFrameOffline.Decode(5,0,"7F 02 31").Outcome=="negative","Freeze frame rejected not missing");
Reject(()=>DiagnosticHex.Parse("GG",8),"Invalid hex rejected");
// v0.9.2: bounded host-side route timeline; no native calls.
var routeFixture=RouteCheck.Interpret(Convert.FromHexString("410008000001"),"obd-route-experimental") with {
    Timeline=new("autodiag.route-timeline.v1",[new(2,RouteEventKind.WriteAccepted),new(10,RouteEventKind.EmptyRead,9),new(20,RouteEventKind.FinalReply)],0,21)
};
var routeReplay=RouteTimelineReview.Replay(routeFixture);
Assert(routeReplay.Source=="offline-unverified"&&!RouteCheck.IsPositive(routeReplay),"Imported route cannot authorize hardware");
var routeReview=RouteTimelineReview.Analyze(new ScriptedRouteTransport(routeFixture));
Assert(routeReview is {Outcome:"positive",ElapsedMs:21,RecordedEvents:3,OmittedEvents:0}&&routeReview.RecordedCounts["EmptyRead"]==1,"Route timeline review");
Reject(()=>RouteTimelineReview.Replay(routeFixture with{Outcome="negative"}),"Contradictory outcome rejected");
Reject(()=>RouteTimelineReview.Replay(routeFixture with{SupportedPids=[]}),"Contradictory PID bitmap rejected");
Reject(()=>RouteTimelineReview.Replay(routeFixture with{Route="16"}),"Invented route mapping rejected");
Reject(()=>RouteTimelineReview.Replay(routeFixture with{Timeline=routeFixture.Timeline! with{Events=[new(2,RouteEventKind.WriteAccepted),new(1,RouteEventKind.FinalReply)]}}),"Nonmonotonic trace rejected");
Reject(()=>RouteTimelineReview.Replay(routeFixture with{Timeline=routeFixture.Timeline! with{Events=[new(2,RouteEventKind.WriteAccepted),new(20,RouteEventKind.Deadline)]}}),"Contradictory terminal event rejected");
Reject(()=>RouteTimelineReview.Replay(routeFixture with{Timeline=routeFixture.Timeline! with{OmittedEvents=1}}),"False overflow marker rejected");
Reject(()=>RouteTimelineReview.Replay(routeFixture with{Timeline=routeFixture.Timeline! with{Events=[new(2,RouteEventKind.WriteAccepted),new(5,RouteEventKind.EmptyRead,17),new(20,RouteEventKind.FinalReply)]}}),"Unexpected read status rejected");
var routeNoReply=RouteCheck.Interpret(null,"offline-unverified") with{Timeline=new("autodiag.route-timeline.v1",[new(1,RouteEventKind.WriteAccepted),new(802,RouteEventKind.Deadline)],0,802)};
Assert(RouteTimelineReview.Replay(routeNoReply).Outcome=="no-final-response","Deadline distinct from DTC-free or positive response");
Assert(RouteTimelineReview.Analyze(new ScriptedRouteTransport(routeFixture with{Timeline=null})).ElapsedMs is null,"Legacy result has no timing, not zero");
var routeOverflow=routeFixture with{Timeline=new("autodiag.route-timeline.v1",new[]{new RouteEvent(1,RouteEventKind.WriteAccepted)}.Concat(Enumerable.Range(2,127).Select(i=>new RouteEvent(i,RouteEventKind.EmptyRead,9))).ToArray(),4,150)};
Assert(RouteTimelineReview.Analyze(new ScriptedRouteTransport(routeOverflow)).OmittedEvents==4,"Bounded trace reports omitted events");
var routeFile=Path.Combine(Path.GetTempPath(),"autodiag-route-"+Guid.NewGuid().ToString("N")+".json");
try {
    RouteTimelineReview.SaveNew(routeFixture,routeFile);
    var loadedRoute=RouteTimelineReview.Load(routeFile);
    Assert(loadedRoute.Outcome=="positive"&&loadedRoute.Source=="offline-unverified"&&!RouteCheck.IsPositive(loadedRoute),"Route export roundtrip stays offline");
    try{RouteTimelineReview.SaveNew(routeFixture,routeFile);throw new Exception("Route overwritten");}catch(IOException){Console.WriteLine("PASS: Route export never overwrites");}
} finally {File.Delete(routeFile);}
// v0.9.3: manual inventory evidence must not infer routes or installed equipment.
var inv=ModuleInventory.DemoCapture();
var invReview=ModuleInventory.Review(inv);
Assert(invReview.Source=="simulation"&&invReview.ReportedPresent==2&&invReview.ReportedAbsent==1&&invReview.IdentityCandidates==1&&invReview.NotObserved==7,"Inventory demo counts and source");
Assert(invReview.Modules.Single(x=>x.Address=="01").PartNumber=="DEMO","Inventory decodes matching identity DID");
Assert(invReview.Modules.Single(x=>x.Address=="16") is {GatewayStatus:"reported-present",IdentityStatus:"no-response"},"No response does not imply not installed");
Assert(invReview.Modules.Single(x=>x.Address=="19").GatewayStatus=="unknown","Missing gateway is unknown");
Assert(ModuleInventory.Review(ModuleInventory.Parse(ReportJson.Serialize(inv with{Source="manual-unverified"}))).Source=="offline-unverified","Imported evidence stays offline");
Reject(()=>ModuleInventory.Review(inv with{Source="live"}),"Invented live source rejected");
Reject(()=>ModuleInventory.Review(inv with{Modules=[inv.Modules[0],inv.Modules[0]]}),"Duplicate address rejected");
Reject(()=>ModuleInventory.Review(inv with{Modules=[inv.Modules[0] with{Address="7E0"}]}),"CAN ID is not a logical module address");
Reject(()=>ModuleInventory.Review(inv with{Modules=[inv.Modules[0] with{PartReply="62F18930303031"}]}),"Wrong identity DID rejected");
Reject(()=>ModuleInventory.Review(inv with{Modules=[inv.Modules[0] with{IdentityStatus="no-response"}]}),"Contradictory status and raw fields rejected");
Reject(()=>ModuleInventory.Review(inv with{Modules=[inv.Modules[0] with{Protocol="kwp2000"}]}),"UDS identity not attributed to KWP");
var contradiction=ModuleInventory.Review(inv with{Modules=[inv.Modules[0] with{GatewayStatus="reported-absent"}]});
Assert(contradiction.IdentityCandidates==0&&contradiction.Modules.Single(x=>x.Address=="01").NextCheck.Contains("Widerspruch"),"Contradictory evidence explicitly flagged");
Assert(ModuleInventory.Review(ModuleInventory.Empty()).NotObserved==VehicleCatalog.Q5.Count,"Empty inventory never claims installation");
var statsEmpty=TelemetryComparison.Describe([],"coolant");
Assert(statsEmpty.Available==0&&statsEmpty.Mean is null&&statsEmpty.LastAgeSeconds is null,"Empty stats preserve missing values");
var statsInput=Telemetry.MakeDemo(20,false).Frames;
var statsExpected=statsInput.Select(x=>x.Values.Single(v=>v.Id=="coolant").Value!.Value).Average();
Assert(Math.Abs(TelemetryComparison.Describe(statsInput,"coolant").Mean!.Value-statsExpected)<1e-9,"Single pass statistics match average");
Console.WriteLine("All v0.9.3 offline checks passed.");
// v0.9.5: digital observations never imply a continuously sampled state.
var dig=DigitalSignals.Demo();var digReview=DigitalSignals.Review(dig);
Assert(digReview.Source=="simulation"&&digReview.PhaseFinding!.Result.Contains("Motorwert unverändert"),"Digital demo phase assessment");
Assert(digReview.Tracks[0] is {Available:6,Missing:1,ObservedChanges:2,UncertainIntervals:2},"Digital missing intervals preserved");
Assert(digReview.Tracks[1] is {Available:7,Missing:0,ObservedChanges:0},"Digital motor sample count");
Assert(DigitalSignals.Review(DigitalSignals.Demo(false)).PhaseFinding!.Result.Contains("wie erwartet"),"Digital healthy fixture");
Assert(DigitalSignals.Review(DigitalSignals.Empty("resume")).PhaseFinding is null,"Empty capture no finding");
var incomplete=dig with{Samples=dig.Samples.Take(3).ToArray()};
Assert(DigitalSignals.Review(incomplete).PhaseFinding is null,"Partial markers do not infer a result");
var longGap=DigitalSignals.Empty("set") with{Samples=[new(0,false,false),new(1001,true,true)]};
Assert(DigitalSignals.Review(longGap).Tracks.All(t=>t.ObservedChanges==0&&t.UncertainIntervals==1),"Long gap is not a measured transition");
Assert(DigitalSignals.Window(dig,100,2) is {Start:1750,End:3500},"Digital zoom right edge");
Assert(DigitalSignals.Window(dig,0,10) is {Start:0,End:350},"Digital zoom left edge");
Assert(DigitalSignals.Window(DigitalSignals.Empty("set"),100,10) is {Start:0,End:1},"Empty digital window nonzero span");
Reject(()=>DigitalSignals.Validate(dig with{Source="live"}),"No invented digital live source");
Reject(()=>DigitalSignals.Validate(dig with{Samples=[new(0,false,false),new(0,true,false)]}),"Duplicate time rejected");
Reject(()=>DigitalSignals.Validate(dig with{Samples=[new(1,false,false),new(0,true,false)]}),"Reversed time rejected");
Reject(()=>DigitalSignals.Validate(dig with{Samples=[new(1,false,false,"during")]}),"Out of order phase rejected");
Reject(()=>DigitalSignals.Validate(dig with{Samples=[new(1,false,false,"before"),new(2,false,false,"before")]}),"Duplicate phase rejected");
Reject(()=>DigitalSignals.Validate(dig with{Samples=[new(1,false,false,"custom")]}),"Unknown marker rejected");
Reject(()=>DigitalSignals.Validate(dig with{Samples=[new(DigitalSignals.MaxMilliseconds+1,false,false)]}),"Duration cap");
Reject(()=>DigitalSignals.Validate(dig with{Step="clutch"}),"Pedal has no column track");
Assert(DigitalSignals.Review(DigitalSignals.Empty("brake-pedal")).Tracks.Single().Channel=="01","Pedal engine-only");
Assert(DigitalSignals.Parse(ReportJson.Serialize(dig with{Source="manual-unverified"})).Source=="offline-unverified","Digital import provenance normalized");
var digPath=Path.Combine(Path.GetTempPath(),"autodiag-digital-"+Guid.NewGuid().ToString("N")+".json");
try{DigitalSignals.SaveNew(dig,digPath);Assert(DigitalSignals.Load(digPath).Samples.SequenceEqual(dig.Samples),"Digital JSON roundtrip");try{DigitalSignals.SaveNew(dig,digPath);throw new Exception("Digital capture overwritten");}catch(IOException){Console.WriteLine("PASS: Digital SaveNew protects existing file");}}finally{File.Delete(digPath);}
var preferenceDir=Path.Combine(Path.GetTempPath(),"autodiag-ui-"+Guid.NewGuid().ToString("N"));
var preferenceFile=Path.Combine(preferenceDir,"ui.user.json");
try {
    Assert(UiPreferenceStore.Load(preferenceFile) is {Status:"default"},"Missing settings fall back");
    var custom=UiPreferences.Default with{Theme="system",Language="en",Width=1400,Height=900,ShowCruise=false};
    UiPreferenceStore.Save(preferenceFile,custom);
    Assert(UiPreferenceStore.Load(preferenceFile).Value==custom,"Preferences roundtrip");
    Reject(()=>UiPreferenceStore.Save(preferenceFile,custom with{Width=100}),"Invalid size rejected before write");
    Assert(UiPreferenceStore.Load(preferenceFile).Value==custom,"Rejected save preserves previous preferences");
    var json=File.ReadAllText(preferenceFile);
    var extra=json.Insert(json.LastIndexOf('}'),",\"confirmHardware\":true");
    Reject(()=>UiPreferenceStore.Parse(System.Text.Encoding.UTF8.GetBytes(extra)),"Diagnostic permission not in preferences schema");
    Reject(()=>UiPreferenceStore.Parse("{}"u8),"Missing required fields rejected");
    Reject(()=>UiPreferenceStore.Parse(new byte[UiPreferenceStore.MaxBytes+1]),"Oversize settings rejected");
    File.WriteAllText(preferenceFile,"invalid");
    Assert(UiPreferenceStore.Load(preferenceFile) is {Status:"invalid-or-unreadable"},"Corrupt settings fall back");
    Assert(File.ReadAllText(preferenceFile)=="invalid","Corrupt settings not overwritten on load");
    UiPreferenceStore.Save(preferenceFile,UiPreferences.Default);
    Assert(UiPreferenceStore.Load(preferenceFile).Value==UiPreferences.Default,"Explicit reset replaces preferences");
    Assert(Directory.GetFiles(preferenceDir).Length==1,"No leftover temporary files");
} finally {if(Directory.Exists(preferenceDir))Directory.Delete(preferenceDir,true);}
var demoFaults=Demo.Faults(Scenario.ResumeFault);
Assert(FaultSearch.Filter(demoFaults," resume ").Count==1,"Case-insensitive fault filter");
Assert(FaultSearch.Filter(demoFaults,"16").Count==1,"Address filter");
Assert(FaultSearch.Filter(demoFaults,"P0128").Count==0,"Unmatched filter");
Assert(FaultSearch.Filter(demoFaults,null).Count==1,"Empty filter shows all");
Assert(FaultSearch.FilterCodes(["P0128","P0300"]," p01 ").SequenceEqual(new[]{"P0128"}),"Standard code filter");
Assert(FaultSearch.FilterCodes(["P0128"],"16").Count==0,"Standard codes do not invent module addresses");
// v0.9.6: synchronized offline measurement selection and cursor evidence.
var mwRecording=Telemetry.MakeDemo(601,true);
var mwSelection=new MeasurementSelection(0,600,0,600,["coolant","rpm","voltage","maf"],90,[new(300,"Testmarker")]);
var mw=MeasurementWorkbench.Review(mwRecording,mwSelection);
Assert(mw.Tracks.Count==4&&mw.CursorDeltaSeconds==600&&mw.Source=="simulation","Four synchronized tracks and source");
Assert(mw.Tracks[0].Delta==mw.Tracks[0].B.Value-mw.Tracks[0].A.Value,"Cursor delta B minus A");
Assert(mw.Tracks[0].ManualReference==90&&mw.Tracks[1].ManualReference is null,"Reference belongs to primary only");
Assert(mw.Tracks[0].ReferenceDeviationA==mw.Tracks[0].A.Value-90,"Reference deviation");
Assert(mw.Markers.Single().Frame==300,"Marker preserved");
Assert(MeasurementWorkbench.Window(601,10,100)==(540,600),"Right pan with zoom");
Assert(MeasurementWorkbench.Window(1,10,100)==(0,0),"Single frame zoom");
Assert(MeasurementWorkbench.CursorIndex(20,40,50)==30,"Cursor frame selection");
Assert(MeasurementWorkbench.Review(mwRecording,mwSelection with{CursorA=600,CursorB=0}).CursorDeltaSeconds==-600,"Reversed cursors retain signed duration");
Reject(()=>MeasurementWorkbench.Review(mwRecording,mwSelection with{Metrics=["rpm","rpm"]}),"Duplicate tracks rejected");
Reject(()=>MeasurementWorkbench.Review(mwRecording,mwSelection with{Metrics=["load","coolant","map","rpm","speed"]}),"Track count bounded");
Reject(()=>MeasurementWorkbench.Review(mwRecording,mwSelection with{First=20}),"Cursor outside selection rejected");
Reject(()=>MeasurementWorkbench.Review(mwRecording,mwSelection with{ManualReference=double.NaN}),"Nonfinite reference rejected");
Reject(()=>MeasurementWorkbench.Review(mwRecording,mwSelection with{Markers=[new(601,"outside")]}),"Marker outside recording rejected");
Reject(()=>MeasurementWorkbench.Review(mwRecording,mwSelection with{Markers=[new(1," ")]}),"Blank marker rejected");
var mwFirst=mwRecording.Frames[0];
var mwObd=mwRecording with{Source="obd-mode01-experimental",Frames=mwRecording.Frames.Take(2).Select((f,i)=>f with{CapturedAt=mwFirst.CapturedAt,Values=f.Values.Select(v=>v with{Quality=i==1&&v.Id=="coolant"?"no-response":"ok",Value=i==1&&v.Id=="coolant"?null:v.Value}).ToArray()}).ToArray()};
var mwMissing=MeasurementWorkbench.Review(mwObd,new(0,1,0,1,["coolant"],90));
Assert(mwMissing.CursorDeltaSeconds==0&&mwMissing.Tracks[0].B.Frame==1,"Duplicate timestamps retain frame identity");
Assert(mwMissing.Tracks[0].Delta is null&&mwMissing.Tracks[0].ReferenceDeviationB is null&&mwMissing.Tracks[0].B.Quality=="no-response","Missing cursor does not interpolate");
Assert(mwMissing.Tracks[0].Statistics.Available==1,"Missing sample excluded from statistics");
var mwFile=Path.Combine(Path.GetTempPath(),"autodiag-selection-"+Guid.NewGuid().ToString("N")+".json");
try {
    File.WriteAllText(mwFile,ReportJson.Serialize(mwSelection));
    Assert(MeasurementWorkbench.LoadSelection(mwFile).Metrics.SequenceEqual(mwSelection.Metrics),"Selection file roundtrip");
    File.WriteAllText(mwFile,"{}");Reject(()=>MeasurementWorkbench.LoadSelection(mwFile),"Missing selection fields rejected");
    File.WriteAllText(mwFile,"{\"first\":0,\"first\":1}");Reject(()=>MeasurementWorkbench.LoadSelection(mwFile),"Duplicate selection field rejected");
} finally {File.Delete(mwFile);}
Console.WriteLine("All v0.9.6 offline checks passed.");
// v0.9.7: offline fault-case evidence and report output.
var fcDemo=FaultCases.Demo();var fcReport=FaultCases.Review(fcDemo);
Assert(fcReport.Source=="simulation"&&fcReport.Codes!.SequenceEqual(new[]{"P0562","P0571"}),"Fault-case source and code decoding");
Assert(fcReport.Comparison!.NewlyReported.SequenceEqual(new[]{"P0562"})&&fcReport.Comparison.NotReportedLater.SequenceEqual(new[]{"P2181"})&&fcReport.Comparison.ReportedBoth.SequenceEqual(new[]{"P0571"}),"Chronological DTC comparison");
Assert(fcReport.FreezeFrames.Single().Status=="code-match-unverified"&&fcReport.FreezeFrames.Single().TriggerCode=="P0571","Frame trigger code match only");
Assert(fcReport.FreezeFrames.Single().Samples.Single(s=>s.Pid==5).Measurement!.Value==67,"Freeze coolant decode");
Assert(fcReport.FreezeFrames.Single().Samples.Single(s=>s.Pid==66).Measurement!.Value==12.5,"Freeze voltage decode");
var fcMissing=FaultCases.Review(fcDemo with{Current=fcDemo.Current with{Outcome="unavailable",Raw=null}});
Assert(fcMissing.Codes is null&&fcMissing.Comparison is null&&fcMissing.FreezeFrames.Single().Status=="current-faults-unavailable","Unavailable DTC response is not empty");
var fcEmpty=FaultCases.Review(fcDemo with{Current=fcDemo.Current with{Raw="4300"}});
Assert(fcEmpty.Codes!.Count==0&&fcEmpty.Comparison!.NotReportedLater.Count==2,"Positive empty response is distinct");
Assert(FaultCases.Review(fcDemo with{Freeze=[new(2,0,"4202000000"),new(5,0,"4205006B")]}).FreezeFrames.Single().Status=="no-stored-frame-indicated","Zero trigger is not a DTC");
Assert(FaultCases.Review(fcDemo with{Freeze=[new(5,0,"4205006B")]}).FreezeFrames.Single().Status=="trigger-unavailable","No trigger inference from a value");
Assert(FaultCases.Review(fcDemo with{Freeze=[new(2,0,"4202002181"),new(5,1,"4205016B")]}).FreezeFrames.Select(x=>x.Status).SequenceEqual(new[]{"trigger-not-in-current-response","trigger-unavailable"}),"Frame separation and unmatched trigger");
Reject(()=>FaultCases.Review(fcDemo with{Current=fcDemo.Current with{Raw="7F0321"}}),"Negative reply rejected as positive case");
Reject(()=>FaultCases.Review(fcDemo with{Previous=fcDemo.Previous! with{Responder="7E9"}}),"Different responder rejected");
Reject(()=>FaultCases.Review(fcDemo with{Previous=fcDemo.Current}),"Same timestamp rejected");
Reject(()=>FaultCases.Review(fcDemo with{Freeze=[new(5,0,"4205006B"),new(5,0,"4205006C")]}),"Duplicate frame PID rejected");
Reject(()=>FaultCases.Review(fcDemo with{Source="live-verified"}),"Unverified case cannot become live-verified");
Assert(FaultCases.Parse(ReportJson.Serialize(fcDemo)).Current.Raw==fcDemo.Current.Raw,"Fault-case JSON roundtrip");
Reject(()=>FaultCases.Parse(ReportJson.Serialize(fcDemo).Replace("+00:00", "")),"Missing explicit timezone rejected");
Reject(()=>FaultCases.Parse("{\"source\":\"simulation\",\"source\":\"manual-unverified\"}"),"Duplicate case property rejected");
Assert(FaultCases.Html(fcReport).Contains("Werkstattbericht")&&FaultCases.Html(fcReport).Contains("simulation")&&FaultCases.Html(fcReport).Contains("Nicht erneut gemeldet"),"HTML keeps source and comparison limits");
Assert(!FaultCases.Html(fcReport with{Responder="<script>test</script>"}).Contains("<script>"),"HTML escapes content");
Console.WriteLine("All v0.9.7 offline checks passed.");
// v0.9.8 — dossier integration and revision safety; all synthetic or explicitly manual.
var dossierDemo=DiagnosticDossier.Demo();var dossierReview=DiagnosticDossier.Review(dossierDemo);
Assert(dossierReview.Source=="simulation"&&dossierReview.Primary.Source=="simulation"&&dossierReview.RelatedFaults?.Source=="simulation","Dossier keeps simulation source");
Assert(dossierReview.Recommended?.Id=="primary/transfer-resume","Dossier prioritizes discrepant GRA signal");
Assert(dossierReview.Steps.Any(s=>s.Id=="faults/P0571"),"Related fault gets separate recommendation");
var noted=DiagnosticDossier.Annotate(dossierDemo,dossierReview.EvidenceRevision,"primary/transfer-resume","blocked","Synthetic: definition unavailable");
var notedReview=DiagnosticDossier.Review(noted);
Assert(notedReview.EvidenceRevision==dossierReview.EvidenceRevision&&notedReview.Recommended?.Id==dossierReview.Recommended?.Id&&notedReview.NextUnreviewed?.Id!="primary/transfer-resume","Note does not change recommendation or evidence revision");
var changedDossier=DiagnosticDossier.Review(noted with{Context="automatic"});
Assert(changedDossier.EvidenceRevision!=notedReview.EvidenceRevision&&changedDossier.StaleNotes==1&&changedDossier.OlderNotes.Count==1&&changedDossier.Recommended?.ReviewState=="unreviewed","Changed evidence invalidates note association");
Reject(()=>DiagnosticDossier.Annotate(noted with{Context="automatic"},dossierReview.EvidenceRevision,"primary/transfer-resume","reviewed","old"),"Stale revision cannot annotate");
Reject(()=>DiagnosticDossier.Annotate(dossierDemo,dossierReview.EvidenceRevision,"primary/transfer-resume","fixed","Not allowed"),"No repair disposition");
Reject(()=>DiagnosticDossier.Annotate(dossierDemo,dossierReview.EvidenceRevision,"missing-step","reviewed","No"),"Unknown recommendation rejected");
Reject(()=>DiagnosticDossier.Review(dossierDemo with{Source="manual-unverified"}),"Mixed fault source rejected");
Reject(()=>DiagnosticDossier.Review(DiagnosticDossier.NewTelemetry("coolant",Telemetry.MakeDemo(2),"cold-start") with{Source="manual-unverified"}),"Mixed telemetry source rejected");
var merged=DiagnosticDossier.MergeDigital(noted,DigitalSignals.Demo(false));var mergedReview=DiagnosticDossier.Review(merged);
Assert(mergedReview.DigitalEvidence.Single().Step=="resume"&&mergedReview.Steps.All(s=>s.Id!="primary/transfer-resume")&&mergedReview.StaleNotes==1,"New digital phase data recomputes findings, preserves old note");
Assert(DiagnosticDossier.Parse(ReportJson.Serialize(merged)).DigitalCaptures?.Count==1,"Dossier roundtrip including original digital evidence");
Reject(()=>DiagnosticDossier.Review(merged with{Signals=dossierDemo.Signals}),"Inconsistent digital phase matrix rejected");
Reject(()=>DiagnosticDossier.MergeDigital(DiagnosticDossier.NewCruise(SignalMatrix.Template,"automatic"),DigitalSignals.Demo()),"Demo capture cannot enter manual case");
Reject(()=>DiagnosticDossier.MergeDigital(dossierDemo,DigitalSignals.Empty("resume") with{Source="simulation"}),"Incomplete phases not imported");
Reject(()=>DiagnosticDossier.Parse("{\"schema\":\"a\",\"schema\":\"b\"}"),"Dossier rejects duplicate JSON property");
var tempCase=DiagnosticDossier.NewTelemetry("coolant",Telemetry.MakeDemo(601,true),"cold-start");
Assert(DiagnosticDossier.Review(tempCase).Primary.Topic=="coolant"&&DiagnosticDossier.Review(tempCase).Source=="simulation","Telemetry case retains topic and source");
Assert(DiagnosticDossier.Parse(ReportJson.Serialize(tempCase)).Telemetry?.Frames.Count==601,"Telemetry dossier roundtrip");
var dossierHtml=WorkshopHtml.Render("AutoDiag · Diagnoseakte",notedReview.Source,DiagnosticDossier.Summary(notedReview));
Assert(dossierHtml.Contains("simulation")&&dossierHtml.Contains("Synthetic: definition unavailable"),"Dossier HTML keeps provenance and note");
var oldStats=Telemetry.MakeDemo(50,true);var newStats=RecordingReview.Analyze(oldStats);
foreach(var stat in newStats.Metrics){var all=oldStats.Frames.Select(f=>f.Values.Single(v=>v.Id==stat.Key).Value).ToArray();Assert(stat.Available==all.Count(x=>x.HasValue)&&stat.Min==all.Min()&&stat.Max==all.Max()&&stat.First==all[0]&&stat.Last==all[^1],"Single-pass stats equivalence: "+stat.Key);}
Assert(Version.TryParse(AppVersion.Value,out _),"Assembly version is parseable");
Console.WriteLine("All v0.9.8 offline checks passed.");
var dossierDiff=DossierComparison.Compare(noted,merged);
Assert(dossierDiff.EvidenceChanges.Any(e=>e.Id=="resume.01"&&e.Before?.State==EvidenceState.Unchanged&&e.After?.State==EvidenceState.Expected),"Dossier diff isolates changed engine evidence");
Assert(dossierDiff.StepChanges.Any(s=>s.Id=="primary/transfer-resume"&&s.Kind=="not-suggested-later"),"Removed recommendation not labelled repaired");
Assert(DossierComparison.Compare(dossierDemo,dossierDemo).EvidenceChanges.Count==0&&DossierComparison.Compare(dossierDemo,dossierDemo).StepChanges.Count==0,"Identical dossier diff empty");
Reject(()=>DossierComparison.Compare(dossierDemo,DiagnosticDossier.NewCruise(SignalMatrix.Template,"automatic")),"Dossier comparison separates simulation and manual");
Console.WriteLine("Dossier revision comparison checks passed.");
