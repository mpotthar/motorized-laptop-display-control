// Spricht die Motorsteuerung (USB-HID 17EF:F010) an: Status lesen, Befehle senden, Ergebnis prüfen.
using Microsoft.Win32.SafeHandles;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

class Motor : IDisposable
{
    public const int MaxLinks = 180, MaxRechts = -90;
    [DllImport("hid.dll")]
    static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")]
    static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")]
    static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")]
    static extern int HidP_GetCaps(IntPtr p, ushort[] c);
    [DllImport("hid.dll", SetLastError = true)]
    static extern bool HidD_SetOutputReport(SafeFileHandle h, byte[] b, int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string n, uint a, uint s, IntPtr z, uint c, uint f, IntPtr t);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_List_SizeW(out int n, ref Guid g, string d, int f);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_ListW(ref Guid g, string d, char[] b, int n, int f);
    public int X, Y;
    public bool Laeuft;
    public Action Neu;
    SafeFileHandle dev;
    int outLen, inLen;
    FileStream fs;
    IAsyncResult rd;
    byte[] buf;
    public Motor()
    {
        Guid g;
        HidD_GetHidGuid(out g);
        int n;
        CM_Get_Device_Interface_List_SizeW(out n, ref g, null, 0);
        var c = new char[n];
        CM_Get_Device_Interface_ListW(ref g, null, c, n, 0);
        foreach (var p in new string (c).Split('\0'))
        {
            if (p.IndexOf("vid_17ef&pid_f010", StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            var h = CreateFileW(p, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
            if (h.IsInvalid)
                continue;
            IntPtr pp;
            var k = new ushort[32];
            if (!HidD_GetPreparsedData(h, out pp))
            {
                h.Close();
                continue;
            }

            HidP_GetCaps(pp, k);
            HidD_FreePreparsedData(pp);
            if (k[1] == 0x00FF && k[0] == 0 && k[3] >= 8 && k[2] >= 10)
            {
                dev = h;
                inLen = k[2];
                outLen = k[3];
                fs = new FileStream(dev, FileAccess.ReadWrite, 1, true);
                Start();
                return;
            }

            h.Close();
        }

        throw new Exception(Sprache.T("Motorsteuerung nicht gefunden"));
    }

    public void Dispose()
    {
        try
        {
            fs.Dispose();
        }
        catch
        {
        }
    }

    void Start()
    {
        buf = new byte[inLen];
        rd = fs.BeginRead(buf, 0, buf.Length, null, null);
    }

    byte[] Lies(int ms)
    {
        if (!rd.AsyncWaitHandle.WaitOne(ms))
            return null;
        fs.EndRead(rd);
        var b = buf;
        Start();
        return b;
    }

    // Protokoll.txt: Befehle und Antworten (ohne Statusabfragen), hoechstens 200 KB.
    static void Notiz(string t)
    {
        if (Einst.Demo)
            return;
        try
        {
            string p = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Einst.Exe), "Protokoll.txt");
            if (File.Exists(p) && new FileInfo(p).Length > 200000)
                File.Delete(p);
            File.AppendAllText(p, DateTime.Now.ToString("dd.MM. HH:mm:ss.fff ") + t + Environment.NewLine);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    bool Sende(byte[] cmd)
    {
        if (cmd[1] != 0x01)
            Notiz("-> " + BitConverter.ToString(cmd) + "  bei Drehwinkel " + X + ", Deckel " + Y);
        var o = new byte[outLen];
        Array.Copy(cmd, o, cmd.Length);
        return HidD_SetOutputReport(dev, o, o.Length);
    }

    bool Auswerten(byte[] b)
    {
        if (b[0] != 0x56 || b[1] != 0x01)
            return false;
        uint lo = BitConverter.ToUInt32(b, 2), hi = BitConverter.ToUInt32(b, 6);
        X = (int)(lo << 18) >> 22;
        Y = (int)(hi << 22) >> 22;
        Laeuft = (lo & 15) == 2 || (lo >> 28) == 2;
        if (Neu != null)
            Neu();
        return true;
    }

    public void Status()
    {
        // Alte Meldungen verwerfen, aber nicht endlos: Ein gestörtes Gerät könnte ununterbrochen senden.
        var ende = DateTime.UtcNow.AddSeconds(1);
        while (DateTime.UtcNow < ende && Lies(5) != null)
        {
        }

        if (!Sende(new byte[] { 0x56, 0x01 }))
            throw new Exception(Sprache.T("Motorsteuerung nicht erreichbar"));
        ende = DateTime.UtcNow.AddSeconds(2);
        while (DateTime.UtcNow < ende)
        {
            var b = Lies(100);
            if (b != null && Auswerten(b))
                return;
        }

        throw new Exception(Sprache.T("Motorsteuerung antwortet nicht"));
    }

    // Prueft nach dem Ende einer Drehung, ob das Ziel erreicht ist. Bleibt das Display vorher stehen, war etwas im Weg.
    void Angekommen(bool drehen, int ziel, int zielY)
    {
        for (int i = 0;; i++)
        {
            Status();
            try
            {
                if (!drehen || Schutz.AmZiel(i, Laeuft, X, ziel, Y, zielY))
                    return;
            }
            catch (Exception)
            {
                Notiz("Ziel " + ziel + "/" + zielY + " nicht erreicht, steht bei " + X + "/" + Y);
                throw;
            }

            Thread.Sleep(Schutz.Takt);
        }
    }

    public void Ausfuehren(string aktion)
    {
        bool neu;
        using (var mx = new Mutex(true, "Local\\DisplaySteuerung", out neu))
        {
            if (!neu)
                throw new Exception(Sprache.T("Ein anderer Befehl läuft noch"));
            if (aktion == "auf")
                Status();
            Schutz.Ablauf(aktion, Einzel, () => X, () => Y);
        }
    }

    // Fuehrt einen Befehl aus. Rueckgabe: Antwortcode des Geraets bei Modus-Befehlen (0 erledigt, 4 war schon dort, 5 nicht ausgefuehrt).
    int Einzel(string aktion)
    {
        Status();
        for (int i = 0; Laeuft && i < 20; i++)
        {
            Thread.Sleep(250);
            Status();
        }

        if (Laeuft)
            throw new Exception(Sprache.T("Das Display bewegt sich noch"));
        string info;
        int ziel, zielY;
        var cmd = Schutz.Befehl(aktion, X, Y, out ziel, out zielY, out info);
        if (cmd == null)
            return 0;
        bool fahrt = cmd[1] == 0x02 && zielY != Y;
        int x0 = X, y0 = Y, xv = X, yv = Y;
        bool bewegt = false, zweiter = false;
        if (!Sende(cmd))
            throw new Exception(Sprache.T("Befehl nicht gesendet"));
        // Manche Befehle bestaetigt das Geraet spaet oder gar nicht: dann zaehlt, ob es sich bewegt hat und wieder steht.
        DateTime start = DateTime.UtcNow, ruhe = start, naechste = start.AddMilliseconds(250);
        while (true)
        {
            var jetzt = DateTime.UtcNow;
            if (jetzt >= naechste)
            {
                Sende(new byte[] { 0x56, 0x01 });
                naechste = DateTime.UtcNow.AddMilliseconds(250);
            }

            var b = Lies(50);
            jetzt = DateTime.UtcNow;
            if (b != null && b[0] == 0x56 && b[1] == cmd[1])
            {
                Notiz("<- " + BitConverter.ToString(b, 0, 10));
                int fx = (int)(BitConverter.ToUInt32(b, 2) >> 26) & 3, fy = (int)(BitConverter.ToUInt32(b, 6) >> 22) & 3;
                bool fehler = fx != 0 || fy != 0;
                if (fehler)
                    try
                    {
                        Status(); // wo steht das Display jetzt?
                    }
                    catch (Exception)
                    {
                        // Ohne Antwort zählt der zuletzt gemeldete Winkel. Die Sperre darf daran nicht scheitern.
                    }

                // Nur ein Befehl, den das Gerät gar nicht angenommen hat, wird wiederholt. Gegen ein Hindernis fährt der Motor nicht noch einmal.
                if (fehler && cmd[1] == 0x02 && !zweiter && !fahrt && !bewegt && !Schutz.IstBlockade(fx, fy, x0, y0, X, Y))
                {
                    zweiter = true;
                    cmd = Schutz.Drehbefehl(ziel, -1);
                    start = ruhe = DateTime.UtcNow;
                    if (!Sende(cmd))
                        throw new Exception(Sprache.T("Befehl nicht gesendet"));
                    continue;
                }

                if (fehler && bewegt)
                    throw Schutz.Blockade(X, ziel, Y, fahrt ? zielY : -1);
                if (fehler)
                    throw Schutz.Geraetefehler(fx, fy, x0, y0, X, Y, ziel, fahrt ? zielY : -1);
                Angekommen(cmd[1] == 0x02, ziel, fahrt ? zielY : -1);
                return cmd[1] == 0x04 ? b[2] & 15 : 0;
            }

            if (b != null && Auswerten(b))
            {
                if (Math.Abs(X - xv) > 1 || Math.Abs(Y - yv) > 1 || Laeuft)
                {
                    ruhe = jetzt;
                    xv = X;
                    yv = Y;
                }

                if (Math.Abs(X - x0) > 2 || Math.Abs(Y - y0) > 2)
                    bewegt = true;
                if (bewegt && (jetzt - ruhe).TotalSeconds > 2.5)
                {
                    Angekommen(cmd[1] == 0x02, ziel, fahrt ? zielY : -1);
                    return 0;
                }
            }

            double t = (jetzt - start).TotalSeconds;
            if (!bewegt && t > 8 || t > 30)
                throw new Exception(Sprache.T("Gerät antwortet nicht auf den Befehl"));
        }
    }
}
