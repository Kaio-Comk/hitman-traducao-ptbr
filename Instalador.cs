using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

static class Instalador
{
    const string Pasta = "HITMAN-PTBR-Completo";

    const string Titulo = "Tradução HITMAN PT-BR";
    const string PaginaSMF = "https://github.com/atampy25/simple-mod-framework/releases";

    [STAThread]
    static int Main(string[] args)
    {
        // uso em linha de comando: /silent "pasta"  ou  /detectar "arquivo de saida"
        if (args.Length == 2 && args[0] == "/silent")
        {
            try { Instalar(args[1]); return 0; } catch { return 1; }
        }
        if (args.Length == 2 && args[0] == "/detectar")
        {
            var jogos = PastasDoJogo();
            File.WriteAllLines(args[1], Procurar(jogos).ToArray());
            return 0;
        }
        Application.EnableVisualStyles();
        var pastasJogo = PastasDoJogo();
        foreach (var achada in Procurar(pastasJogo))
        {
            var r = MessageBox.Show("Tradução de FrankieScheuer, ImPedrooooo e SilentUser07, completada por IA.\n\n" +
                "Achei o Simple Mod Framework em:\n" + achada + "\n\nInstalar a tradução aqui?",
                Titulo, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return 2;
            if (r == DialogResult.Yes) return Executar(achada);
        }
        var resposta = MessageBox.Show("Não achei o Simple Mod Framework, que é necessário para a tradução.\n\n" +
            "Sim: abrir a página para baixá-lo (depois rode este instalador de novo).\n" +
            "Não: escolher a pasta manualmente.",
            Titulo, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Information);
        if (resposta == DialogResult.Yes) { System.Diagnostics.Process.Start(PaginaSMF); return 2; }
        if (resposta == DialogResult.Cancel) return 2;
        while (true)
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "Escolha a pasta do Simple Mod Framework ou a pasta do HITMAN";
                d.ShowNewFolderButton = false;
                if (pastasJogo.Count > 0) d.SelectedPath = pastasJogo[0];
                if (d.ShowDialog() != DialogResult.OK) return 2;
                var lista = new List<string>();
                Olhar(d.SelectedPath, 2, lista);
                if (lista.Count > 0) return Executar(lista[0]);
                MessageBox.Show("Não há Simple Mod Framework nessa pasta. Escolha de novo.", Titulo);
            }
        }
    }

    static int Executar(string raiz)
    {
        try
        {
            InstalarComJanela(raiz);
        }
        catch (Exception e)
        {
            MessageBox.Show("Não foi possível instalar:\n" + e.Message +
                "\n\nFeche o Mod Manager e o jogo e tente de novo. Se continuar, abra o instalador como administrador.", Titulo);
            return 1;
        }
        MessageBox.Show("Instalado!\n\nAgora abra o Mod Manager, ative \"HITMAN PT-BR Completo\" e clique em Deploy.", Titulo);
        return 0;
    }

    // pastas onde o HITMAN pode estar: bibliotecas da Steam, Epic e Xbox
    static List<string> PastasDoJogo()
    {
        var bases = new List<string>();
        var steam = new List<string>();
        Somar(steam, Registro(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath"));
        Somar(steam, Registro(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"));
        foreach (var raiz in steam.ToArray())
        {
            string vdf = Path.Combine(raiz, @"steamapps\libraryfolders.vdf");
            if (!File.Exists(vdf)) continue;
            foreach (Match m in Regex.Matches(Ler(vdf), "\"path\"\\s+\"([^\"]+)\""))
                Somar(steam, m.Groups[1].Value.Replace(@"\\", @"\"));
        }
        foreach (var d in DriveInfo.GetDrives())
        {
            if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
            string r = d.RootDirectory.FullName;
            Somar(steam, Path.Combine(r, "SteamLibrary"));
            Somar(bases, Path.Combine(r, "XboxGames"));
            Somar(bases, Path.Combine(r, @"Program Files\Epic Games"));
            Somar(bases, Path.Combine(r, "Epic Games"));
            Somar(bases, Path.Combine(r, "Games"));
            Somar(bases, r);
        }
        foreach (var raiz in steam) Somar(bases, Path.Combine(raiz, @"steamapps\common"));

        var jogos = new List<string>();
        foreach (var b in bases)
            foreach (var p in Subpastas(b))
                if (Path.GetFileName(p).IndexOf("hitman", StringComparison.OrdinalIgnoreCase) >= 0) Somar(jogos, p);
        string epic = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests");
        if (Directory.Exists(epic))
            foreach (var item in Directory.GetFiles(epic, "*.item"))
            {
                var m = Regex.Match(Ler(item), "\"InstallLocation\"\\s*:\\s*\"([^\"]+)\"");
                if (!m.Success) continue;
                string p = m.Groups[1].Value.Replace(@"\\", @"\");
                if (p.IndexOf("hitman", StringComparison.OrdinalIgnoreCase) >= 0 && Directory.Exists(p)) Somar(jogos, p);
            }
        return jogos;
    }

    static List<string> Procurar(List<string> jogos)
    {
        var lista = new List<string>();
        // ao lado do instalador
        string aqui = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        for (int i = 0; i < 3 && aqui != null; i++, aqui = Path.GetDirectoryName(aqui))
            Olhar(aqui, 0, lista);
        foreach (var j in jogos) Olhar(j, 2, lista);
        // quem deixou o framework fora da pasta do jogo
        foreach (var f in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.UserProfile })
        {
            string p = Environment.GetFolderPath(f);
            Olhar(p, 1, lista);
            if (f == Environment.SpecialFolder.UserProfile) Olhar(Path.Combine(p, "Downloads"), 2, lista);
        }
        foreach (var d in DriveInfo.GetDrives())
            if (d.DriveType == DriveType.Fixed && d.IsReady) Olhar(d.RootDirectory.FullName, 1, lista);
        return lista;
    }

    static void Olhar(string pasta, int niveis, List<string> achadas)
    {
        if (EhFramework(pasta)) { Somar(achadas, pasta); return; }
        if (niveis > 0)
            foreach (var p in Subpastas(pasta)) Olhar(p, niveis - 1, achadas);
    }

    static string[] Subpastas(string p)
    {
        try { return Directory.GetDirectories(p); } catch (Exception) { return new string[0]; }
    }

    static string Ler(string arquivo)
    {
        try { return File.ReadAllText(arquivo); } catch (Exception) { return ""; }
    }

    static string Registro(string chave, string valor)
    {
        try { return Registry.GetValue(chave, valor, null) as string; } catch (Exception) { return null; }
    }

    static void Somar(List<string> lista, string p)
    {
        if (string.IsNullOrEmpty(p) || !Directory.Exists(p)) return;
        p = Path.GetFullPath(p.Replace('/', '\\'));
        if (!lista.Exists(x => string.Equals(x, p, StringComparison.OrdinalIgnoreCase))) lista.Add(p);
    }

    static volatile int total, feitos;

    // copia em outra thread, para a janela continuar respondendo e mostrar o andamento
    static void InstalarComJanela(string raiz)
    {
        total = 0; feitos = 0;
        Exception erro = null;
        var copia = new Thread(() => { try { Instalar(raiz); } catch (Exception e) { erro = e; } });
        using (var f = new Form { ClientSize = new System.Drawing.Size(400, 100), Text = Titulo,
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog, ControlBox = false })
        {
            var texto = new Label { Text = "Preparando...", AutoSize = true, Left = 20, Top = 18 };
            var barra = new ProgressBar { Left = 20, Top = 48, Width = 360, Height = 24 };
            f.Controls.Add(texto);
            f.Controls.Add(barra);
            var relogio = new System.Windows.Forms.Timer { Interval = 200 };
            relogio.Tick += (o, a) =>
            {
                if (total > 0)
                {
                    barra.Maximum = total;
                    barra.Value = Math.Min(feitos, total);
                    texto.Text = "Copiando os arquivos: " + (100 * barra.Value / total) + "% (não feche)";
                }
                if (!copia.IsAlive) { relogio.Stop(); f.Close(); }
            };
            f.Shown += (o, a) => { copia.Start(); relogio.Start(); };
            f.ShowDialog();
            relogio.Dispose();
        }
        copia.Join();
        if (erro != null) throw new Exception(erro.Message, erro);
    }

    static bool EhFramework(string p)
    {
        return Directory.Exists(Path.Combine(p, "Mods")) && File.Exists(Path.Combine(p, "Deploy.exe"));
    }

    static void Instalar(string raiz)
    {
        if (!EhFramework(raiz)) throw new Exception("Pasta inválida.");
        string mods = Path.GetFullPath(Path.Combine(raiz, "Mods"));
        string destino = Path.Combine(mods, Pasta);
        string temp = Path.Combine(raiz, "instalando-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("mod.zip"))
        using (var z = new ZipArchive(s, ZipArchiveMode.Read))
        {
            string baseTemp = Path.GetFullPath(temp) + Path.DirectorySeparatorChar;
            total = z.Entries.Count;
            foreach (var e in z.Entries)
            {
                feitos++;
                if (e.FullName.EndsWith("/")) continue;
                string alvo = Path.GetFullPath(Path.Combine(temp, e.FullName.Replace('/', Path.DirectorySeparatorChar)));
                if (!alvo.StartsWith(baseTemp)) throw new Exception("Arquivo fora da pasta de destino.");
                Directory.CreateDirectory(Path.GetDirectoryName(alvo));
                e.ExtractToFile(alvo, true);
            }
        }
        // a versão anterior é guardada fora de Mods, nunca apagada
        if (Directory.Exists(destino))
            Directory.Move(destino, Path.Combine(raiz, Pasta + "-anterior-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")));
        Directory.Move(Path.Combine(temp, Pasta), destino);
        Directory.Delete(temp);
    }
}
