using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
[assembly: AssemblyTitle("Profili PC")]
[assembly: AssemblyVersion("1.0.0.0")]

class Scheda : Button {
    public string Titolo, Sotto, Riga; public Color Tinta; public char Icona; public bool Attiva; public float K = 1;
    bool sopra, giu;
    public Scheda() {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Cursor = Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e) { sopra = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { sopra = giu = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { giu = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { giu = false; Invalidate(); base.OnMouseUp(e); }
    static Color Mix(Color a, Color b, float t) {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }
    public static GraphicsPath Tondo(RectangleF r, float s) {
        var p = new GraphicsPath(); s *= 2;
        p.AddArc(r.X, r.Y, s, s, 180, 90); p.AddArc(r.Right - s, r.Y, s, s, 270, 90);
        p.AddArc(r.Right - s, r.Bottom - s, s, s, 0, 90); p.AddArc(r.X, r.Bottom - s, s, s, 90, 90);
        p.CloseFigure(); return p;
    }
    static Font F(string nome, float px, FontStyle st) { return new Font(nome, px, st, GraphicsUnit.Pixel); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Finestra.Fondo);
        var b = Color.FromArgb(29, 33, 43);
        var fondo = Mix(b, Tinta, Attiva ? 0.20f : giu ? 0.16f : sopra ? 0.10f : 0.03f);
        using (var p = Tondo(new RectangleF(1.5f * K, 1.5f * K, Width - 3 * K, Height - 3 * K), 14 * K)) {
            using (var br = new SolidBrush(fondo)) g.FillPath(br, p);
            using (var pn = new Pen(Attiva || Focused ? Tinta : Mix(b, Tinta, 0.35f), (Attiva ? 2f : 1.2f) * K)) g.DrawPath(pn, p);
        }
        var q = new RectangleF(20 * K, (Height - 52 * K) / 2, 52 * K, 52 * K);
        using (var p = Tondo(q, 13 * K)) using (var br = new SolidBrush(Tinta)) g.FillPath(br, p);
        Disegna(g, q);
        using (var c = new SolidBrush(Color.FromArgb(240, 242, 247))) using (var c2 = new SolidBrush(Color.FromArgb(168, 175, 190)))
        using (var f1 = F("Segoe UI Semibold", 18 * K, FontStyle.Regular)) using (var f2 = F("Segoe UI", 13 * K, FontStyle.Regular)) {
            g.DrawString(Titolo, f1, c, 86 * K, 13 * K);
            g.DrawString(Sotto, f2, c2, 87 * K, 39 * K);
            g.DrawString(Riga, f2, c2, 87 * K, 58 * K);
        }
        if (Attiva) using (var f = F("Segoe UI Semibold", 12 * K, FontStyle.Regular)) {
            var r = new RectangleF(Width - 78 * K, 14 * K, 60 * K, 23 * K);
            using (var p = Tondo(r, 11 * K)) using (var br = new SolidBrush(Tinta)) g.FillPath(br, p);
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(Color.FromArgb(18, 21, 28))) g.DrawString("Attivo", f, br, r, sf);
        }
    }
    void Disegna(Graphics g, RectangleF q) {
        var st = g.Save(); g.TranslateTransform(q.X + 14 * K, q.Y + 14 * K); g.ScaleTransform(K, K);
        var s = Color.FromArgb(18, 21, 28);
        using (var br = new SolidBrush(s)) using (var pn = new Pen(s, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) {
            if (Icona == 'f') g.FillPolygon(br, new[] { new PointF(14, 0), new PointF(3, 14), new PointF(11, 14), new PointF(9, 24), new PointF(21, 9.5f), new PointF(13, 9.5f) });
            else if (Icona == 'b') {
                using (var p = Tondo(new RectangleF(1, 6, 18, 12), 2.5f)) g.DrawPath(pn, p);
                g.DrawLine(pn, 23, 10, 23, 14); g.FillRectangle(br, 4, 9, 9, 6);
            } else if (Icona == 'a') { g.DrawArc(pn, 2, 2, 20, 20, 200, 140); g.DrawArc(pn, 2, 2, 20, 20, 20, 140); g.DrawLines(pn, new[] { new PointF(17, 5.5f), new PointF(21.5f, 7.5f), new PointF(23, 2.5f) }); g.DrawLines(pn, new[] { new PointF(7, 18.5f), new PointF(2.5f, 16.5f), new PointF(1, 21.5f) }); }
            else { g.DrawArc(pn, 3, 3, 18, 18, 215, 290); g.DrawLines(pn, new[] { new PointF(4, 1.5f), new PointF(4, 7.5f), new PointF(10, 7.5f) }); }
        }
        g.Restore(st);
    }
}

class Finestra : Form {
    public static readonly Color Fondo = Color.FromArgb(18, 21, 28);
    static readonly Color Chiaro = Color.FromArgb(240, 242, 247), Grigio = Color.FromArgb(168, 175, 190);
    public readonly Scheda auto, turbo, eco, reset; public readonly Label stato; readonly Label corrente, aperti;
    readonly System.Windows.Forms.Timer orologio = new System.Windows.Forms.Timer { Interval = 3000 };
    public volatile bool Occupata; public Energia.Esito Ultimo; readonly float k; readonly Pc pc; Profilo ora; bool rete;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);

    public Finestra(Pc pc) {
        this.pc = pc; const int W = 860; int H = pc.Batteria ? 556 : 446;
        var area = Screen.PrimaryScreen.WorkingArea; float dpi; using (var g = CreateGraphics()) dpi = g.DpiX / 96f;
        k = Math.Min(dpi, Math.Min((area.Width - 20f) / W, (area.Height - 50f) / H));
        AutoScaleMode = AutoScaleMode.None; Text = "Profili PC"; BackColor = Fondo;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(P(W), P(H));
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Testo("Profili PC", 24, Chiaro, 24, 18, 460, 34, true);
        corrente = Testo("", 13, Grigio, 24, 54, 460, 20, false);
        int y = 84;
        if (pc.Batteria) { auto = Nuova('a', "Automatico", "Massimo con il caricatore, risparmio a batteria", "Windows cambia da solo quando lo stacchi", Color.FromArgb(120, 178, 255), y); y += 102; }
        turbo = Nuova('f', "Massime prestazioni", "Giochi, download e lavori pesanti", pc.HzMax > 60 ? "Potenza piena, schermo a " + pc.HzMax + " Hz" : "Potenza piena", Color.FromArgb(255, 122, 107), y); y += 102;
        eco = Nuova('b', pc.Batteria ? "Risparmio batteria" : "Risparmio energia", "Programmazione, navigazione e studio", pc.HzMax > 60 && pc.Ha60 ? "Consumi al minimo, schermo a 60 Hz" : "Consumi al minimo", Color.FromArgb(94, 201, 150), y); y += 102;
        reset = Nuova('r', "Torna come prima", "Rimette il piano energetico che avevi", "Elimina tutto ciò che l'app ha aggiunto", Color.FromArgb(150, 165, 192), y); y += 100;
        stato = Testo("", 13, Color.FromArgb(200, 206, 218), 24, y + 6, 456, 42, false);
        int x = 516, yy = 24;
        Testo("Il tuo PC", 15, Chiaro, x, yy, 320, 22, true); yy += 28;
        foreach (var r in Scheda1()) { Testo(r[0], 12, Grigio, x, yy, 84, 18, false); int h = r[1].Length > 34 ? 36 : 18; Testo(r[1], 13, Chiaro, x + 84, yy - 1, 236, h + 2, false); yy += h + 6; }
        yy += 14; Testo("Scelto per questo PC", 15, Chiaro, x, yy, 320, 22, true); yy += 28;
        foreach (var r in Regole.Spiega(pc)) { int h = r.Length > 46 ? 36 : 18; Testo(r, 13, Grigio, x, yy, 320, h + 2, false); yy += h + 6; }
        var c = Regole.Consiglio(pc);
        if (c != "") { yy += 8; Testo(c, 13, Color.FromArgb(240, 200, 120), x, yy, 320, 38, false); yy += 42; }
        aperti = Testo("", 13, Color.FromArgb(240, 200, 120), x, yy, 320, 56, false);
        if (auto != null) auto.Click += delegate { Avvia(Profilo.Auto); };
        turbo.Click += delegate { Avvia(Profilo.Turbo); };
        eco.Click += delegate { Avvia(Profilo.Eco); };
        reset.Click += delegate { Avvia(Profilo.Nessuno); };
        orologio.Tick += delegate { Tic(); };
        Load += delegate { Prepara(); };
        FormClosing += (s, e) => { if (Occupata) e.Cancel = true; };
    }
    IEnumerable<string[]> Scheda1() {
        string mod = (pc.Marca + " " + pc.Modello).Trim();
        if (mod != "" && !mod.Contains("System Product") && !mod.Contains("To Be Filled")) yield return new[] { "Modello", mod };
        yield return new[] { "Processore", pc.Cpu };
        yield return new[] { "Core", pc.Ibrido ? pc.Core + " (" + (pc.Core - pc.CoreEfficienti) + " potenti, " + pc.CoreEfficienti + " efficienti)" : pc.Core.ToString() };
        foreach (var g in pc.Gpu.Distinct().Take(2)) yield return new[] { "Grafica", g };
        if (pc.RamGb > 0) yield return new[] { "Memoria", pc.RamGb + " GB" };
        yield return new[] { "Schermo", pc.HzMax > 60 ? "fino a " + pc.HzMax + " Hz" : pc.HzAttuali + " Hz" };
    }
    int P(float v) { return (int)Math.Round(v * k); }
    Label Testo(string t, float px, Color c, int x, int y, int w, int h, bool forte) {
        var l = new Label { Text = t, UseMnemonic = false, Font = new Font(forte ? "Segoe UI Semibold" : "Segoe UI", px * k, FontStyle.Regular, GraphicsUnit.Pixel), ForeColor = c, Bounds = new Rectangle(P(x), P(y), P(w), P(h)) };
        Controls.Add(l); return l;
    }
    Scheda Nuova(char i, string t, string s, string r, Color c, int y) {
        var x = new Scheda { Icona = i, Titolo = t, Sotto = s, Riga = r, Tinta = c, K = k, Bounds = new Rectangle(P(22), P(y), P(460), P(92)), AccessibleName = t, AccessibleDescription = s, Text = t };
        Controls.Add(x); return x;
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); try { int v = 1; DwmSetWindowAttribute(Handle, 20, ref v, 4); } catch { } }
#if DEMO
    void Prepara() { ora = pc.Batteria ? Profilo.Auto : Profilo.Turbo; Mostra(); corrente.Text = pc.Batteria ? "A batteria, carica 82%" : "PC fisso"; stato.Text = "Fatto: profilo attivo."; aperti.Text = "Aperti in background, consumano: Programma A, Programma B."; }
    void Tic() { }
#else
    void Prepara() {
        rete = Energia.ARete(); Tic(); orologio.Start();
        try { ora = Energia.Corrente(); stato.Text = ora == Profilo.Nessuno ? "Nessun profilo attivo: il PC usa il tuo piano energetico." : "Scegli un profilo per cambiare."; } catch (Exception x) { stato.Text = "Errore: " + x.Message; }
        Mostra();
    }
    int giro;
    void Tic() {
        var b = SystemInformation.PowerStatus; bool r = Energia.ARete();
        string t = !pc.Batteria ? "PC fisso, alimentato dalla presa" : r ? "Caricatore collegato" : "A batteria";
        if (pc.Batteria && b.BatteryLifePercent <= 1) t += ", carica " + (int)Math.Round(b.BatteryLifePercent * 100) + "%";
        if (corrente.Text != t) corrente.Text = t;
        if (r != rete) { rete = r; if (!Occupata && ora == Profilo.Auto) Energia.AdattaSchermo(ora, pc); }
        if (giro++ % 5 == 0) { var a = Regole.Aperti(); aperti.Text = a == "" ? "" : "Aperti in background, consumano: " + a + "."; }
    }
#endif
    void Mostra() {
        if (auto != null) auto.Attiva = ora == Profilo.Auto;
        turbo.Attiva = ora == Profilo.Turbo; eco.Attiva = ora == Profilo.Eco;
        foreach (Control c in Controls) if (c is Scheda) c.Invalidate();
    }
    void Avvia(Profilo p) {
        if (Occupata) return;
        Occupata = true; stato.Text = "Attendi, sto applicando...";
        new Thread(() => {
            string esito; var fine = Profilo.Nessuno;
            try {
                if (p == Profilo.Nessuno) { Energia.Ripristina(); esito = "Fatto: il PC è tornato come prima."; }
                else {
                    var e = Ultimo = Energia.Applica(p, pc);
                    esito = "Fatto: " + e.Fatte + " regolazioni attive su questo PC.";
                    if (p == Profilo.Turbo && !Energia.ARete()) esito += " Collega il caricatore: a batteria la potenza è limitata.";
                    if (e.Rifiutate > 0) esito += " Windows ne ha rifiutate " + e.Rifiutate + ".";
                }
            } catch (Exception x) { esito = "Errore: " + x.Message; }
            try { fine = Energia.Corrente(); } catch { }
            BeginInvoke((Action)(() => { ora = fine; Mostra(); stato.Text = esito; Occupata = false; }));
        }).Start();
    }
}

static class Avvio {
    [STAThread] static void Main(string[] arg) {
        bool prima; using (new Mutex(true, "ProfiliPCApp", out prima)) {
            if (!prima) { MessageBox.Show("Profili PC è già aperta."); return; }
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
#if DEMO
            // Dati inventati, solo per le schermate
            var pc = arg[0] == "1" ? new Pc { Cpu = "Processore ibrido", Marca = "Esempio", Modello = "Portatile", Core = 10, Classi = 2, CoreEfficienti = 6, Gpu = { "Scheda video dedicata", "Grafica integrata" }, RamGb = 24, HzAttuali = 120, HzMax = 120, Ha60 = true, Batteria = true }
                : new Pc { Cpu = "Processore a 8 core", Core = 8, Gpu = { "Scheda video dedicata" }, RamGb = 24, HzAttuali = 100, HzMax = 100, Ha60 = true };
#else
            var pc = Pc.Leggi();
#endif
            var f = new Finestra(pc);
#if PROVA
            f.Shown += delegate { Prova.Vai(f, pc); };
#endif
            Application.Run(f);
        }
    }
}
#if PROVA
static class Prova {
    static readonly string D = Path.GetDirectoryName(Application.ExecutablePath);
    static void L(string s) { File.AppendAllText(Path.Combine(D, "esito-prova.txt"), s + "\r\n"); }
    static string Stato() { var m = Energia.Modi(); return "piano=" + Energia.Attivo() + " hz=" + Schermo.Ora() + " modi=" + (m == null ? "assenti" : m[0] + "/" + m[1]) + " residui=" + Energia.Residui(); }
    public static void Vai(Finestra f, Pc pc) {
        new Thread(() => {
            try {
                L("PC: " + pc.Marca + " " + pc.Modello + " | " + pc.Cpu + " | core " + pc.Core + " classi " + pc.Classi + " eff " + pc.CoreEfficienti + " | " + string.Join(" + ", pc.Gpu.ToArray()) + " | ram " + pc.RamGb + " | hz " + pc.HzAttuali + " max " + pc.HzMax + " 60:" + pc.Ha60 + " | batteria " + pc.Batteria + " | basso " + pc.BassoConsumo);
                L("PRIMA " + Stato());
                foreach (var b in new[] { f.auto, f.turbo, f.eco, f.reset }) {
                    if (b == null) continue;
                    f.Ultimo = null; f.Invoke((Action)(() => b.PerformClick()));
                    while (f.Occupata) Thread.Sleep(100);
                    Thread.Sleep(2500);
                    L("== " + b.Titolo + " | " + f.stato.Text); L(Stato()); if (f.Ultimo != null) L(f.Ultimo.Righe.ToString());
                    if (b == f.eco) f.Invoke((Action)(() => { using (var i = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(i, new Rectangle(0, 0, f.Width, f.Height)); i.Save(Path.Combine(D, "esito-prova.png")); } }));
                }
            } catch (Exception x) { L("ECCEZIONE " + x); }
            L("FINE"); f.Invoke((Action)f.Close);
        }).Start();
    }
}
#endif
