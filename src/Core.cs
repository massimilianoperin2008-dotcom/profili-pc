using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

enum Profilo { Nessuno, Auto, Turbo, Eco }

// ---------- Riconoscimento del PC ----------
class Pc {
    public string Cpu = "Processore", Marca = "", Modello = "";
    public List<string> Gpu = new List<string>();
    public int Core = 4, Classi = 1, CoreEfficienti, RamGb, HzAttuali = 60, HzMax = 60;
    public bool Batteria, Ha60;

    public bool Ibrido { get { return Classi > 1; } }
    // Processori sottili o a basso consumo: scaldano subito, vanno trattati diversamente
    public bool BassoConsumo { get { return Regex.IsMatch(Cpu, @"(\b[iI]\d-\d{4,5}(U|Y|G\d)\b)|(Ultra \d \d{3}[UV]\b)|(\bN\d{2,4}\b)|Celeron|Pentium|Atom|(Ryzen.*\b\d{4}(U|C|e)\b)|Snapdragon|\bCore \d \d{3}U\b"); } }
    // Ryzen X3D con due chiplet: nei giochi Windows deve poter spegnere il chiplet senza cache
    public bool X3dDoppio { get { return Regex.IsMatch(Cpu, @"(7900|7945HX|7950|9900|9950|9955HX)\s?X?3D", RegexOptions.IgnoreCase); } }
    bool G(string r) { return Gpu.Any(x => Regex.IsMatch(x, r, RegexOptions.IgnoreCase)); }
    public bool Nvidia { get { return G("nvidia|geforce|quadro"); } }

    public static Pc Leggi() {
        var p = new Pc();
        Prova(() => { using (var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")) p.Cpu = Pulisci((string)k.GetValue("ProcessorNameString")); });
        Prova(() => { using (var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS")) { p.Marca = "" + k.GetValue("SystemManufacturer"); p.Modello = "" + k.GetValue("SystemProductName"); } });
        Prova(() => {
            using (var s = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_VideoController"))
                foreach (ManagementObject o in s.Get())
                    if (("" + o["PNPDeviceID"]).StartsWith("PCI", StringComparison.OrdinalIgnoreCase)) p.Gpu.Add(Pulisci("" + o["Name"]));
        });
        Prova(p.LeggiCore);
        Prova(() => { ulong kb; if (GetPhysicallyInstalledSystemMemory(out kb)) p.RamGb = (int)Math.Round(kb / 1048576.0); });
        Prova(() => { p.Batteria = (SystemInformation.PowerStatus.BatteryChargeStatus & (BatteryChargeStatus)128) == 0; });
        Prova(() => { int a; bool h; var m = Schermo.Modi(out a, out h); p.HzAttuali = a; p.HzMax = m.Count > 0 ? m.Max() : a; p.Ha60 = m.Contains(60); });
        return p;
    }
    static void Prova(Action a) { try { a(); } catch { } }
    public static string Pulisci(string s) {
        s = Regex.Replace(s ?? "", @"\((R|TM|tm|C)\)|CPU|Processor|\d+th Gen|@.*$|\d+-Core|with Radeon.*$", " ");
        return Regex.Replace(s, @"\s+", " ").Trim();
    }
    void LeggiCore() {
        int len = 0; GetLogicalProcessorInformationEx(0, IntPtr.Zero, ref len);
        var b = Marshal.AllocHGlobal(len);
        try {
            if (!GetLogicalProcessorInformationEx(0, b, ref len)) return;
            var c = new List<int>();
            for (int o = 0; o < len; o += Marshal.ReadInt32(b, o + 4)) c.Add(Marshal.ReadByte(b, o + 9));
            Core = c.Count; Classi = c.Distinct().Count(); CoreEfficienti = Classi > 1 ? c.Count(x => x < c.Max()) : 0;
        } finally { Marshal.FreeHGlobal(b); }
    }
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetLogicalProcessorInformationEx(int r, IntPtr b, ref int len);
    [DllImport("kernel32.dll")] static extern bool GetPhysicallyInstalledSystemMemory(out ulong kb);
}

// ---------- Regole: dal PC alle regolazioni ----------
// Verso: +1 solo se alza, -1 solo se abbassa, 0 valore esatto, 2 tempo (0 = mai), cosi' un profilo non peggiora mai cio' che c'e' gia'
class Voce {
    public Guid Sub, Set; public uint Val; public int Verso; public string Nome;
    public uint Scegli(uint ora) {
        switch (Verso) {
            case 1: return Math.Max(ora, Val);
            case -1: return Math.Min(ora, Val);
            case 2: return ora == 0 ? Val : Math.Min(ora, Val);
            default: return Val;
        }
    }
}
static class Regole {
    const string CPU = "54533251-82be-4824-96c1-47b60b740d00";
    const string MAX = "bc5038f7-23e0-4960-96da-33abaf5935e", MIN = "893dee8e-2bef-41e0-89c6-b55d0929964", EPP = "36687f9e-e3a5-4dbf-b1dc-15eb381c686", PARK = "0cc5b647-c1df-4637-891a-dec35c31858";
    static void A(List<Voce> l, string nome, string sub, string set, int val, int verso) { l.Add(new Voce { Nome = nome, Sub = new Guid(sub), Set = new Guid(set), Val = (uint)val, Verso = verso }); }

    public static int TettoPotenti(Pc p) {
        if (p.Ibrido) return p.BassoConsumo ? 60 : 50;
        int t = p.Core >= 8 ? 55 : p.Core >= 6 ? 65 : p.Core >= 4 ? 75 : 90;
        return p.BassoConsumo ? Math.Min(90, t + 10) : t;
    }
    public const int TettoEfficienti = 70;
    public static bool MinimoPieno(Pc p) { return !p.BassoConsumo && !p.X3dDoppio; }

    public static List<Voce> Turbo(Pc p, bool rete) {
        var l = new List<Voce>();
        for (int c = 0; c < Math.Max(1, Math.Min(3, p.Classi)); c++) {
            A(l, "cpu max " + c, CPU, MAX + "cde"[c], 100, 1);
            A(l, "cpu min " + c, CPU, MIN + "cde"[c], MinimoPieno(p) ? 100 : 5, 1);
            A(l, "cpu preferenza " + c, CPU, EPP + "345"[c], 0, 0);
            if (c < 2 && !p.X3dDoppio) A(l, "core attivi " + c, CPU, PARK + "34"[c], 100, 1);
        }
        A(l, "turbo cpu", CPU, "be337238-0d82-4146-a960-4f3749d470c7", 2, 0);
        A(l, "raffreddamento", CPU, "94d3a615-a899-4ac5-ae2b-e4d8f634367f", 1, 0);
        Comuni(l, true);
        if (rete) A(l, "sospensione", "238c9fa8-0aad-41ed-83f4-97be242c8f20", "29f6c1db-86da-48c5-9fdb-f2b67b1f44da", 0, 0);
        return l;
    }
    public static List<Voce> Eco(Pc p, bool rete) {
        var l = new List<Voce>(); int n = Math.Max(1, Math.Min(3, p.Classi));
        for (int c = 0; c < n; c++) {
            A(l, "cpu max " + c, CPU, MAX + "cde"[c], c == n - 1 ? TettoPotenti(p) : TettoEfficienti, -1);
            A(l, "cpu min " + c, CPU, MIN + "cde"[c], 5, -1);
            A(l, "cpu preferenza " + c, CPU, EPP + "345"[c], 100, 1);
            if (c < 2) A(l, "core attivi " + c, CPU, PARK + "34"[c], p.Ibrido && c == 1 ? 0 : p.Core <= 2 ? 50 : 10, -1);
        }
        A(l, "turbo cpu", CPU, "be337238-0d82-4146-a960-4f3749d470c7", 0, 0);
        A(l, "raffreddamento", CPU, "94d3a615-a899-4ac5-ae2b-e4d8f634367f", 0, 0);
        if (p.Ibrido) {
            A(l, "programmi sui core efficienti", CPU, "93b8b6dc-0698-4d1c-9ee4-0644e900c85d", 4, 0);
            A(l, "attivita' brevi sui core efficienti", CPU, "bae08b81-2d5e-4688-ad6a-13243356654b", 4, 0);
        }
        Comuni(l, false);
        A(l, "spegnimento schermo", "7516b95f-f776-4464-8c53-06167f40cc99", "3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e", rete ? 300 : 120, 2);
        if (!rete) {
            A(l, "sospensione", "238c9fa8-0aad-41ed-83f4-97be242c8f20", "29f6c1db-86da-48c5-9fdb-f2b67b1f44da", 300, 2);
            A(l, "risparmio energetico Windows", "de830923-a562-41af-a086-e3a2c6bad2da", "e69653ca-cf7f-4f05-aa73-cb833fa90ad4", 100, 1);
        }
        return l;
    }
    static void Comuni(List<Voce> l, bool turbo) {
        A(l, "PCIe", "501a4d13-42af-4429-9fd1-a8218c268e20", "ee12f906-d277-404b-b6da-e5fa1a576df5", turbo ? 0 : 2, 0);
        A(l, "Wi-Fi", "19cbb8fa-5279-450e-9fac-8a3d5fedd0c1", "12bbebe6-58d6-4636-95bb-3217ef867c1a", turbo ? 0 : 3, 0);
        A(l, "USB", "2a737441-1930-4402-8d77-b2bebba308a3", "48e6b7a6-50f5-4782-a5d4-53bb8f07e226", turbo ? 0 : 1, 0);
        // Voci dei driver: esistono solo se c'e' quella scheda video
        A(l, "grafica Intel", "44f3beca-a7c0-460e-9df2-bb8b99e0cba6", "3619c3f2-afb2-4afc-b0e9-e7fef372de36", turbo ? 2 : 0, 0);
        A(l, "grafica AMD", "c763b4ec-0e50-4b6b-9bed-2b92a6ee884e", "7ec1751b-60ed-4588-afb5-9819d3d77d90", turbo ? 3 : 0, 0);
        A(l, "doppia grafica AMD", "e276e160-7cb0-43c6-b20b-73f5dce39954", "a1662ab2-9d34-4e53-ba8b-2639b9e20857", turbo ? 3 : 0, 0);
    }

    public static List<string> Spiega(Pc p) {
        var r = new List<string>();
        if (p.Ibrido) r.Add("Risparmio: core potenti al " + TettoPotenti(p) + "%, lavoro ai core efficienti");
        else r.Add("Risparmio: processore al " + TettoPotenti(p) + "%, senza turbo");
        if (p.X3dDoppio) r.Add("Massimo: gestione dei core lasciata a Windows, serve alla cache X3D");
        else if (p.BassoConsumo) r.Add("Massimo: turbo pieno, ma riposo permesso per non surriscaldare");
        else r.Add("Massimo: tutti i " + p.Core + " core sempre svegli, turbo pieno");
        if (p.HzMax > 60 && p.Ha60) r.Add("Schermo: 60 Hz in risparmio, " + p.HzMax + " Hz al massimo" + (p.Batteria ? ". In Automatico cambia solo con l'app aperta" : ""));
        else r.Add("Schermo: resta a " + p.HzAttuali + " Hz");
        if (!p.Batteria) r.Add("PC senza batteria: il risparmio riduce i consumi dalla presa");
        return r;
    }
    public static string Consiglio(Pc p) {
        string m = (p.Marca + " " + p.Modello).ToLowerInvariant(), app = null;
        if (!p.Batteria && !Regex.IsMatch(m, "predator|omen|alienware")) return "";
        if (m.Contains("predator") || m.Contains("nitro")) app = m.Contains("nitro") ? "NitroSense" : "PredatorSense";
        else if (m.Contains("asus")) app = Regex.IsMatch(m, "rog|tuf") ? "Armoury Crate" : "MyASUS";
        else if (m.Contains("lenovo")) app = "Lenovo Vantage";
        else if (m.Contains("micro-star") || m.Contains("msi")) app = "MSI Center";
        else if (m.Contains("omen") || m.Contains("victus")) app = "OMEN Gaming Hub";
        else if (m.Contains("alienware")) app = "Alienware Command Center";
        string t = app != null ? "Ventole e potenza della scheda video si regolano solo in " + app + "."
            : p.Batteria ? "Se il produttore ha un suo programma per le ventole, impostalo su Prestazioni quando giochi." : "";
        return t;
    }
    static readonly string[,] Pesanti = { { "steam", "Steam" }, { "epicgameslauncher", "Epic Games" }, { "docker desktop", "Docker" }, { "discord", "Discord" }, { "ubisoftconnect", "Ubisoft Connect" }, { "upc", "Ubisoft Connect" }, { "eadesktop", "EA" }, { "battle.net", "Battle.net" }, { "wallpaper64", "Wallpaper Engine" }, { "teams", "Teams" }, { "ms-teams", "Teams" }, { "obs64", "OBS" } };
    public static string Aperti() {
        var n = new HashSet<string>();
        try { foreach (var p in Process.GetProcesses()) { n.Add(p.ProcessName.ToLowerInvariant()); p.Dispose(); } } catch { }
        var t = new List<string>();
        for (int i = 0; i < Pesanti.GetLength(0); i++) if (n.Contains(Pesanti[i, 0]) && !t.Contains(Pesanti[i, 1])) t.Add(Pesanti[i, 1]);
        return string.Join(", ", t.ToArray());
    }
}

// ---------- Schermo: cambi temporanei, mai salvati in Windows ----------
static class Schermo {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int EnumDisplaySettingsW(string n, int m, byte[] d);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsW(byte[] d, int f);
    static byte[] Leggi(int m) { var d = new byte[220]; d[68] = 220; return EnumDisplaySettingsW(null, m, d) == 0 ? null : d; }
    static int I(byte[] d, int o) { return BitConverter.ToInt32(d, o); }
    public static List<int> Modi(out int attuale, out bool ok) {
        var r = new List<int>(); attuale = 60; ok = false; var c = Leggi(-1); if (c == null) return r;
        ok = true; attuale = I(c, 184); byte[] d;
        for (int i = 0; (d = Leggi(i)) != null; i++)
            if (I(d, 172) == I(c, 172) && I(d, 176) == I(c, 176) && I(d, 168) == I(c, 168) && (I(d, 180) & 2) == 0 && !r.Contains(I(d, 184))) r.Add(I(d, 184));
        return r;
    }
    public static int Ora() { var c = Leggi(-1); return c == null ? 0 : I(c, 184); }
    public static void Imposta(int hz) {
        var d = Leggi(-1); if (d == null || I(d, 184) == hz) return;
        BitConverter.GetBytes(hz).CopyTo(d, 184); BitConverter.GetBytes(0x5C0000).CopyTo(d, 72);
        if (ChangeDisplaySettingsW(d, 2) == 0) ChangeDisplaySettingsW(d, 0);
    }
    public static void Salvata() { ChangeDisplaySettingsW(null, 0); }
}

// ---------- Piani energetici di Windows ----------
static class Energia {
    static readonly Guid[] Miei = { new Guid("c0a80003-7e57-4a11-9c01-5055acec0003"), new Guid("c0a80001-7e57-4a11-9c01-5055acec0001"), new Guid("c0a80002-7e57-4a11-9c01-5055acec0002") };
    static readonly string[] Nomi = { "Profili PC - Automatico", "Profili PC - Massime prestazioni", "Profili PC - Risparmio" };
    static readonly Guid Bilanciato = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
    static readonly Guid ModoMax = new Guid("ded574b5-45a0-4f42-8737-46345c09c238"), ModoEco = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ProfiliPortatile");
    static readonly string FPiano = Path.Combine(Dir, "piano-originale.txt"), FModi = Path.Combine(Dir, "modalita-originali.txt");

    [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr r, out IntPtr g);
    [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(IntPtr r, ref Guid g);
    [DllImport("powrprof.dll")] static extern uint PowerDuplicateScheme(IntPtr r, ref Guid src, ref IntPtr dst);
    [DllImport("powrprof.dll")] static extern uint PowerDeleteScheme(IntPtr r, ref Guid g);
    [DllImport("powrprof.dll")] static extern uint PowerWriteFriendlyName(IntPtr r, ref Guid g, IntPtr a, IntPtr b, byte[] s, uint n);
    [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(IntPtr r, ref Guid g, ref Guid s, ref Guid v, out uint x);
    [DllImport("powrprof.dll")] static extern uint PowerReadDCValueIndex(IntPtr r, ref Guid g, ref Guid s, ref Guid v, out uint x);
    [DllImport("powrprof.dll")] static extern uint PowerWriteACValueIndex(IntPtr r, ref Guid g, ref Guid s, ref Guid v, uint x);
    [DllImport("powrprof.dll")] static extern uint PowerWriteDCValueIndex(IntPtr r, ref Guid g, ref Guid s, ref Guid v, uint x);
    [DllImport("powrprof.dll")] static extern uint PowerReadValueMax(IntPtr r, ref Guid s, ref Guid v, out uint x);
    [DllImport("powrprof.dll")] static extern uint PowerEnumerate(IntPtr r, IntPtr g, IntPtr s, uint acc, uint i, byte[] b, ref uint n);
    // Solo Windows 11 recente: il cursore "Modalita' risparmio energia" delle Impostazioni
    [DllImport("powrprof.dll")] static extern uint PowerGetUserConfiguredACPowerMode(out Guid g);
    [DllImport("powrprof.dll")] static extern uint PowerGetUserConfiguredDCPowerMode(out Guid g);
    [DllImport("powrprof.dll")] static extern uint PowerSetUserConfiguredACPowerMode(ref Guid g);
    [DllImport("powrprof.dll")] static extern uint PowerSetUserConfiguredDCPowerMode(ref Guid g);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);

    public static Guid Attivo() {
        IntPtr p; if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0) throw new Exception("Windows non indica il piano energetico attivo.");
        try { return (Guid)Marshal.PtrToStructure(p, typeof(Guid)); } finally { LocalFree(p); }
    }
    static List<Guid> Piani() {
        var l = new List<Guid>();
        for (uint i = 0; ; i++) { var b = new byte[16]; uint n = 16; if (PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 16, i, b, ref n) != 0) break; l.Add(new Guid(b)); }
        return l;
    }
    static bool Attiva(Guid g) { return PowerSetActiveScheme(IntPtr.Zero, ref g) == 0 && Attivo() == g; }
    public static Profilo Corrente() { int i = Array.IndexOf(Miei, Attivo()); return i < 0 ? Profilo.Nessuno : (Profilo)(i + 1); }

    static Guid Riserva() { var p = Piani().Where(x => !Miei.Contains(x)).ToList(); return p.Contains(Bilanciato) || p.Count == 0 ? Bilanciato : p[0]; }
    static Guid? Salvato() {
        Guid g; if (!File.Exists(FPiano) || !Guid.TryParse(File.ReadAllText(FPiano).Trim(), out g)) return null;
        return Piani().Contains(g) ? g : Riserva();
    }
    public static Guid[] Modi() {
        try { Guid a, d; if (PowerGetUserConfiguredACPowerMode(out a) == 0 && PowerGetUserConfiguredDCPowerMode(out d) == 0) return new[] { a, d }; } catch (EntryPointNotFoundException) { }
        return null;
    }
    static void ImpostaModi(Guid a, Guid d) {
        try { PowerSetUserConfiguredACPowerMode(ref a); PowerSetUserConfiguredDCPowerMode(ref d); } catch (EntryPointNotFoundException) { }
    }
    static void Elimina() { foreach (var x in Miei) { var g = x; PowerDeleteScheme(IntPtr.Zero, ref g); } }

    static uint Leggi(Guid p, Voce v, bool rete, out uint x) {
        return rete ? PowerReadACValueIndex(IntPtr.Zero, ref p, ref v.Sub, ref v.Set, out x) : PowerReadDCValueIndex(IntPtr.Zero, ref p, ref v.Sub, ref v.Set, out x);
    }
    public class Esito { public int Fatte, Assenti, Rifiutate; public StringBuilder Righe = new StringBuilder(); }
    static void Scrivi(Guid piano, List<Voce> voci, bool rete, Esito e) {
        foreach (var v in voci) {
            uint ora, dopo, max; string dove = (rete ? "presa    " : "batteria ") + v.Nome;
            if (Leggi(piano, v, rete, out ora) != 0) { e.Assenti++; e.Righe.AppendLine("  assente  " + dove); continue; }
            uint val = v.Scegli(ora);
            if (PowerReadValueMax(IntPtr.Zero, ref v.Sub, ref v.Set, out max) == 0 && max > 0 && val > max) val = max;
            uint r = rete ? PowerWriteACValueIndex(IntPtr.Zero, ref piano, ref v.Sub, ref v.Set, val) : PowerWriteDCValueIndex(IntPtr.Zero, ref piano, ref v.Sub, ref v.Set, val);
            bool ok = r == 0 && Leggi(piano, v, rete, out dopo) == 0 && dopo == val;
            if (ok) e.Fatte++; else e.Rifiutate++;
            e.Righe.AppendLine((ok ? "  ok       " : "  RIFIUTATA ") + dove + ": " + ora + " -> " + val);
        }
    }
    public static bool ARete() { return SystemInformation.PowerStatus.PowerLineStatus != PowerLineStatus.Offline; }

    public static Esito Applica(Profilo p, Pc pc) {
        var orig = Salvato();
        if (orig == null) {
            var a = Attivo(); orig = Miei.Contains(a) ? Riserva() : a;
            Directory.CreateDirectory(Dir); File.WriteAllText(FPiano, orig.Value.ToString());
        }
        if (!File.Exists(FModi)) { var m = Modi(); if (m != null) File.WriteAllText(FModi, m[0] + "\r\n" + m[1]); }
        if (!Attiva(orig.Value)) throw new Exception("Windows non riattiva il piano originale.");
        Elimina();
        var src = orig.Value; var id = Miei[(int)p - 1];
        var mem = Marshal.AllocHGlobal(16);
        try { Marshal.StructureToPtr(id, mem, false); var dst = mem; if (PowerDuplicateScheme(IntPtr.Zero, ref src, ref dst) != 0) throw new Exception("Windows non permette di creare un piano energetico."); }
        finally { Marshal.FreeHGlobal(mem); }
        var nome = Encoding.Unicode.GetBytes(Nomi[(int)p - 1] + "\0"); PowerWriteFriendlyName(IntPtr.Zero, ref id, IntPtr.Zero, IntPtr.Zero, nome, (uint)nome.Length);
        var e = new Esito(); bool tr = p != Profilo.Eco, tb = p == Profilo.Turbo;
        Scrivi(id, tr ? Regole.Turbo(pc, true) : Regole.Eco(pc, true), true, e);
        if (pc.Batteria) Scrivi(id, tb ? Regole.Turbo(pc, false) : Regole.Eco(pc, false), false, e);
        if (!Attiva(id)) { Attiva(src); throw new Exception("Windows non attiva il profilo. Ho lasciato il piano originale."); }
        if (File.Exists(FModi)) ImpostaModi(tr ? ModoMax : ModoEco, tb ? ModoMax : ModoEco);
        AdattaSchermo(p, pc);
        return e;
    }
    public static void AdattaSchermo(Profilo p, Pc pc) {
        if (p == Profilo.Nessuno || pc.HzMax <= 60 || !pc.Ha60) return;
        Schermo.Imposta(p == Profilo.Turbo || (p == Profilo.Auto && ARete()) ? pc.HzMax : 60);
    }
    public static void Ripristina() {
        var orig = Salvato(); bool nostro = Corrente() != Profilo.Nessuno;
        if (orig == null && nostro) orig = Riserva();
        if (orig != null && !Attiva(orig.Value)) throw new Exception("Windows non riattiva il piano originale.");
        Elimina();
        if (File.Exists(FModi)) {
            var r = File.ReadAllLines(FModi); Guid a, d;
            if (r.Length > 1 && Guid.TryParse(r[0], out a) && Guid.TryParse(r[1], out d)) ImpostaModi(a, d);
            File.Delete(FModi);
        }
        if (File.Exists(FPiano)) File.Delete(FPiano);
        if (Directory.Exists(Dir) && Directory.GetFileSystemEntries(Dir).Length == 0) Directory.Delete(Dir);
        if (orig != null) Schermo.Salvata();
    }
    public static bool Residui() { return Directory.Exists(Dir) || Piani().Any(x => Miei.Contains(x)); }
}
