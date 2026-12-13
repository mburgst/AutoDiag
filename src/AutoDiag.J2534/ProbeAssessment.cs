namespace AutoDiag.J2534;

public sealed record ProbeAssessment(string State,string Detail)
{
    public static ProbeAssessment Review(ProbeResult result)
    {
        switch(result)
        {
            case {Source:not "hardware-probe"}:
                return new("invalid-source","Die Antwort stammt nicht aus der Adapterprobe.");
            case var _ when result.ApiVersion?.Trim()!="04.04":
                return new("api-mismatch","Die Adapterantwort meldet keine J2534-API 04.04. Prüfung hier beenden.");
            case {VoltageStatus:not "ok"} or {SupplyVoltage:null}:
                return new("voltage-unavailable","Kein gültiger Spannungswert gemeldet. Prüfung hier beenden.");
            case var _ when result.SupplyVoltage is double supply&&(!double.IsFinite(supply)||supply is <11.8 or >15.5):
                return new("voltage-out-of-range","Die gemeldete Spannung liegt außerhalb des Entwicklungsbereichs 11,8–15,5 V. Prüfung hier beenden.");
            default:
                return new("within-development-limits","API und einzelner Spannungswert liegen im erwarteten Bereich. Weitere Schritte erfordern eine eigene Freigabe.");
        }
    }
}
