using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;

static class Instalador
{
    const string Pasta = "HITMAN-PTBR-Completo";

    [STAThread]
    static int Main(string[] args)
    {
        // uso em linha de comando: /silent "pasta do Simple Mod Framework"
        if (args.Length == 2 && args[0] == "/silent")
        {
            try { Instalar(args[1]); return 0; } catch { return 1; }
        }
        Application.EnableVisualStyles();
        MessageBox.Show("Este instalador copia a tradução PT-BR para o Simple Mod Framework.\nTradução de FrankieScheuer, ImPedrooooo e SilentUser07, completada por IA.\n\n" +
            "Na próxima janela, escolha a pasta do Simple Mod Framework (a que contém a pasta \"Mods\" e o Deploy.exe).",
            "Tradução HITMAN PT-BR");
        while (true)
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "Pasta do Simple Mod Framework";
                d.ShowNewFolderButton = false;
                if (d.ShowDialog() != DialogResult.OK) return 2;
                if (!EhFramework(d.SelectedPath))
                {
                    MessageBox.Show("Essa pasta não parece ser a do Simple Mod Framework (não achei Deploy.exe e a pasta Mods). Escolha de novo.", "Tradução HITMAN PT-BR");
                    continue;
                }
                try
                {
                    Cursor.Current = Cursors.WaitCursor;
                    using (var f = Espera()) { f.Show(); Application.DoEvents(); Instalar(d.SelectedPath); }
                }
                catch (Exception e)
                {
                    MessageBox.Show("Não foi possível instalar:\n" + e.Message + "\n\nFeche o Mod Manager e o jogo e tente de novo.", "Tradução HITMAN PT-BR");
                    return 1;
                }
                MessageBox.Show("Instalado!\n\nAgora abra o Mod Manager, ative \"HITMAN PT-BR Completo\" e clique em Deploy.", "Tradução HITMAN PT-BR");
                return 0;
            }
        }
    }

    static Form Espera()
    {
        var f = new Form { Width = 380, Height = 110, Text = "Tradução HITMAN PT-BR", StartPosition = FormStartPosition.CenterScreen, ControlBox = false };
        f.Controls.Add(new Label { Text = "Copiando os arquivos, aguarde...", AutoSize = true, Left = 20, Top = 25 });
        return f;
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
            foreach (var e in z.Entries)
            {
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
