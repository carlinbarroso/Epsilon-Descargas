using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

[assembly: System.Reflection.AssemblyVersion("3.0.16.2")]
[assembly: System.Reflection.AssemblyFileVersion("3.0.16.2")]

internal sealed class AsistenteTPS : Form
{
    private const string CarpetaPredeterminada = @"C:\Epsilon";
    private readonly TextBox origen = new TextBox { ReadOnly = true, Dock = DockStyle.Fill };
    private readonly TextBox informe = new TextBox
    {
        ReadOnly = true, Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Both,
        WordWrap = false
    };
    private readonly Button elegir = new Button { Text = "Elegir carpeta…", AutoSize = true };
    private readonly Button elegirDiccionario = new Button { Text = "Elegir diccionario…", AutoSize = true, Enabled = false };
    private readonly Button analizar = new Button { Text = "Analizar", AutoSize = true, Enabled = false };
    private readonly Button convertir = new Button { Text = "Convertir", AutoSize = true, Enabled = false };
    private readonly Button cancelar = new Button { Text = "Cancelar conversión", AutoSize = true, Enabled = false };
    private readonly Button seguirLog = new Button { Text = "Seguir log del motor", AutoSize = true, Enabled = false };
    private readonly Button abrirResultados = new Button { Text = "Abrir carpeta de resultados", AutoSize = true, Enabled = false };
    private readonly Button reemplazar = new Button { Text = "Sobrescribir TPS de origen…", AutoSize = true, Enabled = false };
    private readonly CheckBox mostrarCompatibles = new CheckBox
    {
        Text = "Mostrar TPS compatibles", AutoSize = true, Enabled = false
    };
    private readonly CheckBox mostrarOmitidos = new CheckBox
    {
        Text = "Mostrar TPS fuera del catálogo", AutoSize = true, Enabled = false
    };
    private readonly Label estadoProgreso = new Label
    {
        Dock = DockStyle.Fill, Height = 22, AutoEllipsis = true, Visible = false
    };
    private readonly ProgressBar barraProgreso = new ProgressBar
    {
        Dock = DockStyle.Fill, Height = 12, Style = ProgressBarStyle.Marquee, Visible = false
    };
    private readonly Perfil perfil;
    private string carpeta;
    private string diccionario;
    private string carpetaResultados;
    private List<TpsPreparado> preparados;
    private ResultadoTPS resultadoVisible;
    private bool ocupado;
    private CancellationTokenSource cancelacionConversion;
    private string rutaLogMotor;
    private VisorLogMotor visorLog;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try { Application.Run(new AsistenteTPS()); }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, "Asistente TPS", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private AsistenteTPS()
    {
        perfil = new Perfil();
        Text = "Asistente TPS " + typeof(AsistenteTPS).Assembly.GetName().Version + " — " + perfil.Destino;
        Width = 920;
        Height = 580;
        MinimumSize = new System.Drawing.Size(640, 360);
        var filas = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), RowCount = 7, ColumnCount = 1 };
        filas.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        filas.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        filas.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        filas.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        filas.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        filas.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        filas.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        filas.Controls.Add(new Label
        {
            Text = "Cerrá Epsilon en todos los puestos antes de analizar los TPS.",
            AutoSize = true, Padding = new Padding(0, 0, 0, 8)
        });
        filas.Controls.Add(origen);
        var botones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        botones.Controls.AddRange(new Control[] { elegir, elegirDiccionario, analizar, convertir, cancelar, seguirLog, abrirResultados, reemplazar });
        filas.Controls.Add(botones);
        var filtros = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        filtros.Controls.AddRange(new Control[] { mostrarCompatibles, mostrarOmitidos });
        filas.Controls.Add(filtros);
        filas.Controls.Add(estadoProgreso);
        filas.Controls.Add(barraProgreso);
        filas.Controls.Add(informe);
        mostrarCompatibles.CheckedChanged += delegate { MostrarInforme(); };
        mostrarOmitidos.CheckedChanged += delegate { MostrarInforme(); };
        Controls.Add(filas);
        FormClosing += (sender, evento) => evento.Cancel = ocupado && evento.CloseReason == CloseReason.UserClosing;

        elegir.Click += delegate
        {
            using (var dialogo = new FolderBrowserDialog
            {
                Description = "Carpeta de datos del cliente", ShowNewFolderButton = false,
                SelectedPath = CarpetaPredeterminada
            })
            {
                if (dialogo.ShowDialog(this) != DialogResult.OK) return;
                carpeta = dialogo.SelectedPath;
                diccionario = null;
                CambiarOrigen();
            }
        };
        elegirDiccionario.Click += delegate { ElegirDiccionario(); };
        analizar.Click += async delegate { await Ejecutar(); };
        convertir.Click += async delegate { await Ejecutar(preparar: true); };
        cancelar.Click += delegate
        {
            cancelar.Enabled = false;
            cancelacionConversion.Cancel();
        };
        seguirLog.Click += delegate
        {
            if (visorLog == null || visorLog.IsDisposed)
            {
                visorLog = new VisorLogMotor(() => rutaLogMotor);
                visorLog.Show(this);
            }
            else visorLog.Activate();
        };
        abrirResultados.Click += delegate { AbrirResultados(); };
        reemplazar.Click += async delegate
        {
            string rutas = String.Join(Environment.NewLine, preparados.Select(tps => tps.Origen));
            if (MessageBox.Show(this, "Se reemplazarán los siguientes TPS convertidos. Se guardará una copia de los originales en " +
                Path.GetTempPath() + "." + Environment.NewLine + Environment.NewLine + rutas +
                Environment.NewLine + Environment.NewLine + "Cerrá Epsilon en todos los puestos antes de continuar.",
                "Sobrescribir TPS de origen", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) == DialogResult.OK)
                await Ejecutar(sobrescribir: true);
        };

        if (Directory.Exists(CarpetaPredeterminada))
        {
            carpeta = CarpetaPredeterminada;
            CambiarOrigen();
            ActiveControl = analizar;
        }
    }

    private void ElegirDiccionario()
    {
        using (var dialogo = new OpenFileDialog { Title = "Diccionario de origen", Filter = "Diccionario Clarion (*.dct)|*.dct" })
        {
            if (dialogo.ShowDialog(this) != DialogResult.OK) return;
            diccionario = dialogo.FileName;
            CambiarOrigen();
            ActiveControl = convertir;
        }
    }

    private void CambiarOrigen()
    {
        origen.Text = diccionario == null ? carpeta : carpeta + " | " + Path.GetFileName(diccionario);
        informe.Clear();
        rutaLogMotor = null;
        seguirLog.Enabled = false;
        elegirDiccionario.Enabled = analizar.Enabled = true;
        convertir.Enabled = diccionario != null;
        reemplazar.Enabled = false;
        carpetaResultados = null;
        abrirResultados.Enabled = false;
        preparados = null;
        resultadoVisible = null;
        mostrarCompatibles.Enabled = mostrarOmitidos.Enabled = false;
    }

    private void MostrarInforme()
    {
        if (resultadoVisible == null) return;
        informe.Text = resultadoVisible.Informe;
        if (mostrarCompatibles.Enabled && mostrarCompatibles.Checked)
            informe.AppendText(Environment.NewLine + Environment.NewLine +
                String.Join(Environment.NewLine, resultadoVisible.Compatibles));
        if (mostrarOmitidos.Enabled && mostrarOmitidos.Checked)
            informe.AppendText(Environment.NewLine + Environment.NewLine +
                String.Join(Environment.NewLine, resultadoVisible.Omitidos));
    }

    private void AbrirResultados()
    {
        try
        {
            if (!Directory.Exists(carpetaResultados))
                throw new DirectoryNotFoundException("La carpeta de resultados ya no está disponible: " + carpetaResultados);
            using (Process.Start(new ProcessStartInfo(carpetaResultados) { UseShellExecute = true })) { }
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "Abrir carpeta de resultados", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private bool ConfirmarConversionParcial(string[] archivos)
    {
        const int maximoVisible = 12;
        string lista = String.Join(Environment.NewLine, archivos.Take(maximoVisible));
        if (archivos.Length > maximoVisible)
            lista += Environment.NewLine + String.Format("… y {0} más. El informe lista todos los TPS pendientes.", archivos.Length - maximoVisible);
        return MessageBox.Show(this,
            "Algunos TPS tienen un esquema sin migración disponible para esta selección o su versión de origen es ambigua." +
            Environment.NewLine + Environment.NewLine + lista + Environment.NewLine + Environment.NewLine +
            "Si continuás, se convertirán los TPS reconocidos y se copiarán los que ya sean compatibles. " +
            "Los TPS pendientes quedarán fuera de la carpeta de resultados y sus originales seguirán en la carpeta de origen." +
            Environment.NewLine + Environment.NewLine + "¿Querés continuar con la conversión parcial?",
            "Conversión parcial de TPS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    private async Task Ejecutar(bool preparar = false, bool sobrescribir = false)
    {
        ocupado = true;
        UseWaitCursor = true;
        Cursor.Current = Cursors.WaitCursor;
        elegir.Enabled = elegirDiccionario.Enabled = analizar.Enabled = convertir.Enabled = reemplazar.Enabled = false;
        abrirResultados.Enabled = false;
        resultadoVisible = null;
        mostrarCompatibles.Enabled = mostrarOmitidos.Enabled = false;
        var lote = preparados;
        preparados = null;
        cancelacionConversion = preparar ? new CancellationTokenSource() : null;
        var cancelacion = preparar ? cancelacionConversion.Token : CancellationToken.None;
        cancelar.Enabled = preparar;
        if (!sobrescribir)
        {
            rutaLogMotor = null;
            seguirLog.Enabled = true;
        }
        string etapa = sobrescribir ? "Preparando el respaldo" : "Buscando los TPS de la carpeta";
        var transcurrido = Stopwatch.StartNew();
        Action actualizarProgreso = () => estadoProgreso.Text =
            cancelacion.IsCancellationRequested ? "Cancelando la conversión…" :
                String.Format("{0}   ({1:hh\\:mm\\:ss} en esta etapa)", etapa, transcurrido.Elapsed);
        var avance = new Progress<string>(mensaje =>
        {
            etapa = mensaje;
            transcurrido.Restart();
            actualizarProgreso();
        });
        var reloj = new System.Windows.Forms.Timer { Interval = 500 };
        reloj.Tick += delegate { actualizarProgreso(); };
        estadoProgreso.Visible = barraProgreso.Visible = true;
        actualizarProgreso();
        reloj.Start();
        string avisoConversion = null;
        try
        {
            if (sobrescribir)
            {
                informe.AppendText(Environment.NewLine + Environment.NewLine + "Sobrescribiendo TPS de origen…" + Environment.NewLine);
                informe.AppendText(await Task.Run(() => TpsPreparado.Sobrescribir(lote, avance)));
                return;
            }
            informe.Clear();
            var logMotor = new Progress<string>(ruta => rutaLogMotor = ruta);
            Func<string[], bool> confirmarParcial = archivos =>
                (bool)Invoke(new Func<bool>(() => ConfirmarConversionParcial(archivos)));
            var resultado = await Task.Run(() => perfil.Procesar(carpeta, diccionario, preparar, avance,
                cancelacion, logMotor, confirmarParcial));
            resultadoVisible = resultado;
            mostrarCompatibles.Enabled = resultado.Compatibles != null && resultado.Compatibles.Length > 0;
            mostrarOmitidos.Enabled = resultado.Omitidos.Length > 0;
            MostrarInforme();
            convertir.Enabled = resultado.PuedePreparar;
            preparados = resultado.Preparados;
            reemplazar.Enabled = preparados != null && preparados.Count > 0;
            if (resultado.CarpetaResultados != null)
            {
                carpetaResultados = resultado.CarpetaResultados;
                avisoConversion = "Las copias validadas quedaron en esta carpeta:" + Environment.NewLine +
                    carpetaResultados + Environment.NewLine + Environment.NewLine +
                    "Para aplicarlas en la carpeta de origen, todavía falta pulsar «Sobrescribir TPS de origen». " +
                    "El asistente respaldará los originales antes de reemplazarlos.";
            }
        }
        catch (OperationCanceledException)
        {
            if (!cancelacion.IsCancellationRequested) throw;
            informe.Text = "Conversión cancelada. Los TPS originales siguen intactos.";
            convertir.Enabled = true;
        }
        catch (Exception error)
        {
            informe.AppendText(Environment.NewLine + "Operación interrumpida. " + error.Message);
            convertir.Enabled = preparar;
        }
        finally
        {
            cancelar.Enabled = false;
            if (cancelacionConversion != null)
            {
                cancelacionConversion.Dispose();
                cancelacionConversion = null;
            }
            reloj.Dispose();
            estadoProgreso.Visible = barraProgreso.Visible = false;
            ocupado = false;
            UseWaitCursor = false;
            Cursor.Current = Cursor;
            elegir.Enabled = elegirDiccionario.Enabled = analizar.Enabled = true;
            abrirResultados.Enabled = carpetaResultados != null;
            seguirLog.Enabled = rutaLogMotor != null;
        }
        if (avisoConversion != null)
            MessageBox.Show(this, avisoConversion, "Copias listas para aplicar", MessageBoxButtons.OK,
                MessageBoxIcon.Information);
    }
}

internal sealed class VisorLogMotor : Form
{
    private readonly TextBox contenido = new TextBox
    {
        Dock = DockStyle.Fill, ReadOnly = true, Multiline = true,
        ScrollBars = ScrollBars.Both, WordWrap = false
    };

    public VisorLogMotor(Func<string> rutaActual)
    {
        Text = "Log del motor";
        Width = 740;
        Height = 400;
        Controls.Add(contenido);
        var reloj = new System.Windows.Forms.Timer { Interval = 1000 };
        reloj.Tick += delegate { Actualizar(rutaActual()); };
        FormClosed += delegate { reloj.Dispose(); };
        Actualizar(rutaActual());
        reloj.Start();
    }

    private void Actualizar(string ruta)
    {
        Text = ruta == null ? "Log del motor" : "Log del motor — " + Path.GetFileName(ruta);
        string texto;
        try
        {
            if (ruta == null || !File.Exists(ruta))
                texto = "Esperando el log del motor…";
            else
            {
                using (var archivo = File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var lector = new StreamReader(archivo, System.Text.Encoding.Default))
                {
                    const int maximo = 64 * 1024;
                    bool recortado = archivo.Length > maximo;
                    if (recortado)
                    {
                        archivo.Seek(-maximo, SeekOrigin.End);
                        lector.ReadLine();
                    }
                    texto = (recortado ? "Últimas líneas del log" + Environment.NewLine : "") + lector.ReadToEnd();
                }
            }
        }
        catch (IOException) { return; }
        catch (UnauthorizedAccessException error) { texto = error.Message; }

        if (contenido.Text == texto) return;
        contenido.Text = texto;
        contenido.SelectionStart = contenido.TextLength;
        contenido.ScrollToCaret();
    }
}

internal sealed class ResultadoTPS
{
    public string Informe;
    public bool PuedePreparar;
    public string[] Compatibles;
    public string[] Omitidos;
    public List<TpsPreparado> Preparados;
    public string CarpetaResultados;
}

internal sealed class TpsPreparado
{
    public readonly string Origen;
    private readonly string copia;
    private readonly byte[] huellaOrigen;
    private readonly byte[] huellaCopia;

    public TpsPreparado(FileStream origen, string copiaValidada, string copiaPublicada)
    {
        Origen = origen.Name;
        copia = copiaPublicada;
        huellaOrigen = Huella(origen);
        using (var archivo = File.OpenRead(copiaValidada))
            huellaCopia = Huella(archivo);
    }

    private static byte[] Huella(Stream archivo)
    {
        archivo.Position = 0;
        using (var sha = SHA256.Create()) return sha.ComputeHash(archivo);
    }

    public static string Sobrescribir(List<TpsPreparado> lote, IProgress<string> avance)
    {
        string respaldo = Path.Combine(Path.GetTempPath(), "AsistenteTPS-" + Guid.NewGuid().ToString("N"));
        var registro = new List<string> { "Copias de los originales: " + respaldo };
        var abiertos = new List<FileStream>();
        var pendientes = new List<string>();
        try
        {
            Directory.CreateDirectory(respaldo);
            for (int i = 0; i < lote.Count; i++)
            {
                var tps = lote[i];
                string nombre = Path.GetFileName(tps.Origen);
                avance.Report(String.Format("Respaldando {0} de {1}: {2}", i + 1, lote.Count, nombre));
                if ((File.GetAttributes(tps.Origen) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException(tps.Origen + " es un vínculo.");
                var original = File.Open(tps.Origen, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                abiertos.Add(original);
                if (!Huella(original).SequenceEqual(tps.huellaOrigen))
                    throw new IOException("El origen cambió desde la preparación: " + tps.Origen);

                using (var copiaOriginal = File.Open(Path.Combine(respaldo, nombre), FileMode.CreateNew, FileAccess.Write))
                {
                    original.Position = 0;
                    original.CopyTo(copiaOriginal);
                    copiaOriginal.Flush(true);
                }
                avance.Report(String.Format("Verificando la copia {0} de {1}: {2}", i + 1, lote.Count, nombre));
                using (var preparado = File.OpenRead(tps.copia))
                {
                    if (!Huella(preparado).SequenceEqual(tps.huellaCopia))
                        throw new IOException("La copia validada cambió desde la preparación: " + tps.copia);
                    string pendiente = Path.Combine(Path.GetDirectoryName(tps.Origen), ".TPS-" + Guid.NewGuid().ToString("N") + ".tmp");
                    using (var archivo = File.Open(pendiente, FileMode.CreateNew, FileAccess.Write))
                    {
                        pendientes.Add(pendiente);
                        preparado.Position = 0;
                        preparado.CopyTo(archivo);
                        archivo.Flush(true);
                    }
                }
            }

            for (int i = 0; i < lote.Count; i++)
            {
                avance.Report(String.Format("Sobrescribiendo {0} de {1}: {2}", i + 1, lote.Count, Path.GetFileName(lote[i].Origen)));
                File.Replace(pendientes[i], lote[i].Origen, null);
                registro.Add("Sobrescrito: " + lote[i].Origen);
            }
        }
        catch (Exception error)
        {
            registro.Add("Reemplazo interrumpido. " + error.Message);
        }
        finally
        {
            foreach (var archivo in abiertos) archivo.Dispose();
            foreach (string pendiente in pendientes)
            {
                try { File.Delete(pendiente); }
                catch (Exception error) { registro.Add("No se pudo limpiar " + pendiente + ": " + error.Message); }
            }
        }
        return String.Join(Environment.NewLine, registro);
    }
}

internal sealed class Perfil
{
    private sealed class Regla
    {
        public string Esquema;
        public string Diccionario;
        public string Motor;
        public string Modo;
    }

    private const int Compatible = 10;
    private const int VersionAnterior = 20;
    private const string ArchivoVersion = "VersionTPS.xml";
    private readonly string carpetaPrograma = Path.GetDirectoryName(typeof(Perfil).Assembly.Location);
    private readonly Dictionary<string, Regla[]> reglas;
    private readonly Dictionary<string, string> diccionarios;
    private readonly Dictionary<string, string> esquemas;
    private readonly string comprobador;
    private readonly string tagDestino;
    private readonly string diccionarioDestino;
    public readonly string Destino;

    public Perfil()
    {
        var perfil = XElement.Load(Path.Combine(carpetaPrograma, "PerfilTPS.xml"));
        Destino = Requerido(perfil, "destino");
        tagDestino = Requerido(perfil, "tag");
        diccionarioDestino = Requerido(perfil, "diccionario");
        esquemas = perfil.Elements("esquema").ToDictionary(e => Requerido(e, "archivo"),
            e => Requerido(e, "id"), StringComparer.OrdinalIgnoreCase);
        comprobador = Programa(Requerido(perfil, "comprobador"));
        diccionarios = perfil.Elements("origen").ToDictionary(d => Requerido(d, "sha256"),
            d => Requerido(d, "diccionario"), StringComparer.OrdinalIgnoreCase);
        reglas = perfil.Elements("tabla").ToDictionary(tabla => Requerido(tabla, "archivo"), tabla =>
            tabla.Elements("migracion").Select(m => new Regla
            {
                Esquema = Requerido(m, "origen"),
                Diccionario = (string)m.Attribute("diccionario"),
                Motor = Programa(Requerido(m, "motor")),
                Modo = Requerido(m, "modo")
            }).ToArray(), StringComparer.OrdinalIgnoreCase);
    }

    private static string Requerido(XElement elemento, string nombre)
    {
        string valor = (string)elemento.Attribute(nombre);
        if (String.IsNullOrWhiteSpace(valor)) throw new InvalidDataException("Falta " + nombre + " en PerfilTPS.xml.");
        return valor;
    }

    private string Programa(string nombre)
    {
        if (nombre != Path.GetFileName(nombre) || !nombre.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("El motor del perfil debe ser un ejecutable de la carpeta del asistente.");
        string ruta = Path.Combine(carpetaPrograma, nombre);
        if (!File.Exists(ruta)) throw new FileNotFoundException("Falta el programa " + nombre + ".");
        return ruta;
    }

    private static int EjecutarMotor(string motor, CancellationToken cancelacion, IProgress<string> logMotor,
        params string[] argumentos)
    {
        cancelacion.ThrowIfCancellationRequested();
        if (argumentos.Any(a => a.Length > 230 || a.IndexOf('"') >= 0 ||
            System.Text.Encoding.Default.GetString(System.Text.Encoding.Default.GetBytes(a)) != a))
            throw new IOException("Hay una ruta demasiado larga o con caracteres que el motor Clarion no admite.");
        var inicio = new ProcessStartInfo(motor, String.Join(" ", argumentos.Select(a => "\"" + a + "\"")))
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(motor),
            CreateNoWindow = true
        };
        using (var proceso = Process.Start(inicio))
        {
            if (logMotor != null && String.Equals(Path.GetFileName(motor), "ActualizarTPS.exe", StringComparison.OrdinalIgnoreCase))
                logMotor.Report(Path.Combine(Path.GetTempPath(), "ActualizarTPS-" + proceso.Id + ".log"));
            while (!proceso.WaitForExit(150))
            {
                if (!cancelacion.IsCancellationRequested) continue;
                try { proceso.Kill(); }
                catch (InvalidOperationException) { if (!proceso.HasExited) throw; }
                proceso.WaitForExit();
                break;
            }
            cancelacion.ThrowIfCancellationRequested();
            return proceso.ExitCode;
        }
    }

    public ResultadoTPS Procesar(string origen, string rutaDiccionario, bool preparar, IProgress<string> avance,
        CancellationToken cancelacion = default(CancellationToken), IProgress<string> logMotor = null,
        Func<string[], bool> confirmarParcial = null)
    {
        if (rutaDiccionario != null) avance.Report("Verificando el diccionario " + Path.GetFileName(rutaDiccionario));
        string diccionario = rutaDiccionario == null ? null : ReconocerDiccionario(rutaDiccionario);
        avance.Report("Buscando los TPS de la carpeta");
        return ProcesarArchivos(Directory.GetFiles(origen).Where(a => EsExtension(a, ".tps")), preparar,
            diccionario, Path.GetFileName(rutaDiccionario), avance, cancelacion, logMotor, confirmarParcial);
    }

    private string ReconocerDiccionario(string ruta)
    {
        if (!EsExtension(ruta, ".dct")) throw new IOException("Elegí un diccionario Clarion (.dct).");
        using (var archivo = File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var sha = SHA256.Create())
        {
            string diccionario;
            if (diccionarios.TryGetValue(BitConverter.ToString(sha.ComputeHash(archivo)).Replace("-", ""), out diccionario))
                return diccionario;
        }
        return null;
    }

    private static bool EsExtension(string ruta, string extension)
    {
        return String.Equals(Path.GetExtension(ruta), extension, StringComparison.OrdinalIgnoreCase);
    }

    private ResultadoTPS ProcesarArchivos(IEnumerable<string> seleccion, bool preparar, string diccionario,
        string nombreDiccionario, IProgress<string> avance, CancellationToken cancelacion, IProgress<string> logMotor,
        Func<string[], bool> confirmarParcial)
    {
        var archivos = seleccion.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToArray();
        if (archivos.Length == 0 || archivos.Any(a => !EsExtension(a, ".tps")))
            throw new IOException("La selección debe contener al menos un archivo TPS.");
        if (archivos.Select(Path.GetFileName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != archivos.Length)
            throw new IOException("La selección contiene TPS con el mismo nombre.");
        var abiertos = new Dictionary<string, FileStream>(StringComparer.OrdinalIgnoreCase);
        string temporal = null;
        try
        {
            foreach (string ruta in archivos)
            {
                cancelacion.ThrowIfCancellationRequested();
                string nombre = Path.GetFileName(ruta);
                if (!esquemas.ContainsKey(nombre)) continue;
                avance.Report("Abriendo para lectura: " + nombre);
                if ((File.GetAttributes(ruta) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("El archivo " + Path.GetFileName(ruta) + " es un vínculo.");
                abiertos.Add(ruta, File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.Read));
            }
            var plan = new Dictionary<string, Regla>(StringComparer.OrdinalIgnoreCase);
            var encabezado = new List<string> { "Destino: " + Destino };
            if (diccionario != null) encabezado.Add("Diccionario de origen: " + diccionario);
            else if (nombreDiccionario != null)
                encabezado.Add("Diccionario sin registrar: " + nombreDiccionario + ". Elegí un diccionario registrado o volvé a seleccionar la carpeta para usar la detección automática.");
            var lineas = new List<string>(encabezado) { "" };
            var compatibles = new List<string>();
            var omitidos = new List<string>();
            var pendientes = new List<string>();
            var detallePendientes = new List<string>();
            var seleccionValidada = new List<string>();
            foreach (string carpeta in archivos.Select(Path.GetDirectoryName).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string ruta = Path.Combine(carpeta, ArchivoVersion);
                if (!File.Exists(ruta)) continue;
                try
                {
                    var manifiesto = XElement.Load(ruta);
                    string tag = (string)manifiesto.Attribute("tag");
                    string dct = (string)manifiesto.Attribute("diccionario");
                    if (manifiesto.Name != "versionTPS" || String.IsNullOrWhiteSpace(tag) || String.IsNullOrWhiteSpace(dct))
                        throw new InvalidDataException();
                    lineas.Add("Versión registrada en " + carpeta + ": " + tag + " / " + dct);
                }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is UnauthorizedAccessException ||
                        ex is System.Xml.XmlException || ex is InvalidDataException)) throw;
                    lineas.Add("No se pudo leer " + ruta + ". Se comprueba el esquema de cada TPS.");
                }
            }
            bool errorLectura = false;
            int revisados = 0;
            foreach (string ruta in archivos)
            {
                cancelacion.ThrowIfCancellationRequested();
                string nombre = Path.GetFileName(ruta);
                if (!abiertos.ContainsKey(ruta))
                {
                    omitidos.Add(nombre + " — tabla fuera del catálogo (omitida)");
                    continue;
                }
                string actual = String.Format("{0} de {1}: {2}", ++revisados, abiertos.Count, nombre);
                avance.Report("Comprobando " + actual);
                int estado = EjecutarMotor(comprobador, cancelacion, logMotor, nombre, ruta);
                if (estado == Compatible)
                {
                    compatibles.Add(nombre + " — compatible con el destino");
                    seleccionValidada.Add(ruta);
                    continue;
                }
                Regla[] opciones;
                if (estado == 12 && reglas.ContainsKey(nombre) && (nombreDiccionario == null || diccionario != null))
                    avance.Report("Identificando el esquema de origen " + actual);
                Regla[] coincidencias = estado == 12 && (nombreDiccionario == null || diccionario != null) &&
                    reglas.TryGetValue(nombre, out opciones)
                    ? opciones
                        .Where(r => diccionario == null ||
                            String.Equals(r.Diccionario, diccionario, StringComparison.OrdinalIgnoreCase))
                        .GroupBy(r => r.Motor, StringComparer.OrdinalIgnoreCase)
                        .SelectMany(motor => motor
                            .GroupBy(r => r.Modo, StringComparer.Ordinal)
                            .Select(modo => modo.First()))
                        .Where(r => EjecutarMotor(
                            r.Motor, cancelacion, logMotor, r.Modo, ruta, "--inspeccionar") == VersionAnterior)
                        .ToArray()
                    : new Regla[0];
                if (coincidencias.Length == 1)
                {
                    plan.Add(ruta, coincidencias[0]);
                    seleccionValidada.Add(ruta);
                    lineas.Add(nombre + " — " + coincidencias[0].Esquema + " → " + Destino);
                }
                else
                {
                    string mensaje = coincidencias.Length > 1 ? "varios esquemas de origen coinciden. Revisá el diccionario de origen (.dct)" :
                        estado == 12 && nombreDiccionario == null && reglas.ContainsKey(nombre) ?
                        "no se identificó el esquema de origen. Podés elegir el diccionario de origen (.dct)" :
                        estado == 12 ? "esquema de origen sin migración disponible para esta selección" :
                        "falló la lectura (código " + estado + ")";
                    string detalle = nombre + " — " + mensaje;
                    lineas.Add(detalle);
                    if (estado == 12)
                    {
                        pendientes.Add(nombre);
                        detallePendientes.Add(detalle);
                    }
                    else errorLectura = true;
                }
            }
            lineas.Add("");
            bool puedePreparar = !errorLectura && plan.Count > 0;
            lineas.Add(errorLectura ? "Corregí los errores de lectura antes de convertir." :
                abiertos.Count == 0 ? "La carpeta no contiene TPS del catálogo." :
                plan.Count == 0 && pendientes.Count == 0 ? "Todos los TPS del catálogo son compatibles con el destino." :
                plan.Count == 0 ? "No se detectaron TPS con una migración disponible." :
                String.Format("{0} de {1} TPS del catálogo requieren conversión.", plan.Count, abiertos.Count));
            if (pendientes.Count > 0)
            {
                lineas.Add(String.Format("Advertencia: {0} TPS del catálogo quedan pendientes.", pendientes.Count));
                if (puedePreparar)
                    lineas.Add("Podés convertir los TPS reconocidos. Los pendientes quedarán fuera de la carpeta de resultados.");
            }
            cancelacion.ThrowIfCancellationRequested();
            if (!preparar || !puedePreparar || (pendientes.Count > 0 &&
                (confirmarParcial == null || !confirmarParcial(pendientes.ToArray()))))
                return new ResultadoTPS
                {
                    Informe = String.Join(Environment.NewLine, lineas),
                    PuedePreparar = puedePreparar,
                    Compatibles = compatibles.ToArray(),
                    Omitidos = omitidos.ToArray()
                };
            cancelacion.ThrowIfCancellationRequested();

            string salida = Path.GetTempPath();
            string nombreSalida = "TPS-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string destino = Path.Combine(Path.GetFullPath(salida), nombreSalida);
            temporal = Path.Combine(salida, "." + nombreSalida + ".preparando");
            Directory.CreateDirectory(temporal);
            var registro = new List<string>(encabezado)
            {
                "Carpeta de copias validadas: " + destino,
                String.Format("Convertidos: {0} | Copiados sin cambios: {1} | Fuera del catálogo: {2} | Pendientes: {3}",
                    plan.Count, compatibles.Count, omitidos.Count, pendientes.Count)
            };
            var versionTPS = new XElement("versionTPS", new XAttribute("tag", tagDestino),
                new XAttribute("diccionario", diccionarioDestino));
            if (pendientes.Count > 0)
            {
                versionTPS.SetAttributeValue("parcial", true);
                registro.Add("");
                registro.Add("Advertencia: conversión parcial. Estos TPS quedaron fuera de la carpeta de resultados:");
                registro.AddRange(detallePendientes);
            }
            var preparados = new List<TpsPreparado>();
            int convertidos = 0;
            int copiados = 0;
            int validados = 0;
            int totalCopias = compatibles.Count;
            var bloqueCopia = new byte[81920];
            foreach (string ruta in seleccionValidada)
            {
                cancelacion.ThrowIfCancellationRequested();
                string nombre = Path.GetFileName(ruta);
                string copia = Path.Combine(temporal, nombre);
                Regla regla;
                if (plan.TryGetValue(ruta, out regla))
                {
                    avance.Report(String.Format("Convirtiendo {0} de {1}: {2}", ++convertidos, plan.Count, nombre));
                    int codigo = EjecutarMotor(regla.Motor, cancelacion, logMotor, regla.Modo, ruta, copia);
                    if (codigo == 21)
                        throw new IOException(nombre + ": un Importe excede el rango del esquema de destino (código 21).");
                    if (codigo != 0) throw new IOException(nombre + ": falló la conversión (código " + codigo + ").");
                }
                else
                {
                    avance.Report(String.Format("Copiando {0} de {1}: {2}", ++copiados, totalCopias, nombre));
                    using (var archivo = File.Open(copia, FileMode.CreateNew, FileAccess.Write))
                    {
                        var original = abiertos[ruta];
                        int leidos;
                        while ((leidos = original.Read(bloqueCopia, 0, bloqueCopia.Length)) > 0)
                        {
                            cancelacion.ThrowIfCancellationRequested();
                            archivo.Write(bloqueCopia, 0, leidos);
                        }
                    }
                }
                avance.Report(String.Format("Validando la copia {0} de {1}: {2}", ++validados, seleccionValidada.Count, nombre));
                if (EjecutarMotor(comprobador, cancelacion, logMotor, nombre, copia) != Compatible)
                    throw new IOException(nombre + ": falló la validación de la copia.");
                if (regla != null)
                    preparados.Add(new TpsPreparado(abiertos[ruta], copia, Path.Combine(destino, nombre)));
                versionTPS.Add(new XElement("tps", new XAttribute("archivo", nombre),
                    new XAttribute("esquema", esquemas[nombre])));
                registro.Add("");
                registro.Add(regla == null ? "Copiado sin cambios y validado: " + nombre :
                    "Convertido y validado: " + nombre + " (" + regla.Modo + ")");
                registro.Add("Origen: " + ruta);
                registro.Add("Salida: " + Path.Combine(destino, nombre));
            }
            string texto = String.Join(Environment.NewLine, registro);
            avance.Report("Guardando los resultados");
            registro.Insert(encabezado.Count + 2,
                "Para aplicar los TPS convertidos, pulsá «Sobrescribir TPS de origen» en el asistente.");
            File.WriteAllLines(Path.Combine(temporal, "InformeTPS.txt"), registro.Concat(omitidos), System.Text.Encoding.UTF8);
            versionTPS.Save(Path.Combine(temporal, ArchivoVersion));
            cancelacion.ThrowIfCancellationRequested();
            Directory.Move(temporal, destino);
            temporal = destino;
            cancelacion.ThrowIfCancellationRequested();
            temporal = null;
            return new ResultadoTPS
            {
                Informe = texto, Omitidos = omitidos.ToArray(), Preparados = preparados, CarpetaResultados = destino
            };
        }
        finally
        {
            foreach (var archivo in abiertos.Values) archivo.Dispose();
            if (temporal != null && Directory.Exists(temporal)) Directory.Delete(temporal, true);
        }
    }
}
