using AutoDiag.Core;
using System.Windows.Input;
namespace AutoDiag.Desktop;
public sealed partial class MainViewModel
{
    public string[] LegacyModes { get; } = ["KWP2000 · Lokaler Identifier", "KWP2000 · ECU-Identifikation", "TP2.0 · Datenframes", "OBD Mode 02 · Freeze Frame"];
    private int _legacyMode;
    private string _legacyId = "";
    private string _legacyFrame = "00";
    private string _legacyInput = "";
    private string _legacyResult = "Noch keine Offline-Auswertung.";
    public int LegacyMode { get => _legacyMode; set { if(value<0||value>=LegacyModes.Length)return;_legacyMode=value;Notify();InvalidateLegacy(); } }
    public string LegacyId { get => _legacyId; set { _legacyId=value;Notify();InvalidateLegacy(); } }
    public string LegacyFrame { get => _legacyFrame; set { _legacyFrame=value;Notify();InvalidateLegacy(); } }
    public string LegacyInput { get => _legacyInput; set { _legacyInput=value;Notify();InvalidateLegacy(); } }
    public string LegacyResult { get => _legacyResult; private set { _legacyResult=value;Notify(); } }
    public ICommand LegacyDecodeCommand { get; private set; } = null!;
    private void InvalidateLegacy()=>LegacyResult="Eingabe geändert; bitte erneut auswerten.";
    private void InitializeLegacy()=>LegacyDecodeCommand=new ActionCommand(_=>{
        try {
            object result = LegacyMode switch {
                0 => KwpOffline.Decode("local",Convert.ToByte(LegacyId,16),LegacyInput),
                1 => KwpOffline.Decode("identity",Convert.ToByte(LegacyId,16),LegacyInput),
                2 => Tp20Offline.Decode(LegacyInput),
                3 => FreezeFrameOffline.Decode(Convert.ToByte(LegacyId,16),Convert.ToByte(LegacyFrame,16),LegacyInput),
                _ => throw new InvalidOperationException("Modus unbekannt")
            };
            LegacyResult=ReportJson.Serialize(result);
        } catch(Exception ex) { LegacyResult="Keine gültige Auswertung: "+ex.Message; }
    });
}
