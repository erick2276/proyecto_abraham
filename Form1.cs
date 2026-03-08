using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using System.Xml.Linq;

namespace EditorTxt
{
    public partial class Form1 : Form
    {
        // Lista que se llena durante el análisis sintáctico
        private List<ElementoTabla> TablaElementos = new List<ElementoTabla>();

        // Nombre de la función actual para marcar scope local
        private string FuncionActual = null;

        // Tipo actual siendo procesado (para pasarlo a Declaracion_Local)
        private string TipoActual = null;

        public Form1()
        {
            InitializeComponent();
            compilarSoluciónToolStripMenuItem.Enabled = false;
        }

        private void Form1_Load(object sender, EventArgs e) { }

        private void nuevoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            richTextBox1.Clear();
            archivo = null;
        }

        private void abrirToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Texto|*.c" };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                archivo = dlg.FileName;
                richTextBox1.Text = File.ReadAllText(archivo);
                Form1.ActiveForm.Text = "Mi Compilador - " + archivo;
                compilarSoluciónToolStripMenuItem.Enabled = true;
            }
        }

        private void guardarToolStripMenuItem_Click(object sender, EventArgs e) => guardar();

        private void guardar()
        {
            var dlg = new SaveFileDialog { Filter = "Texto|*.c" };
            if (archivo != null)
                File.WriteAllText(archivo, richTextBox1.Text);
            else if (dlg.ShowDialog() == DialogResult.OK)
            {
                archivo = dlg.FileName;
                File.WriteAllText(archivo, richTextBox1.Text);
            }
        }

        private void guardarComoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "Texto|*.c" };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                archivo = dlg.FileName;
                File.WriteAllText(archivo, richTextBox1.Text);
                Form1.ActiveForm.Text = "Mi Compilador - " + archivo;
            }
        }

        private void salirToolStripMenuItem_Click(object sender, EventArgs e) => Application.Exit();

        private char Tipo_caracter(int c)
        {
            if (c == -1) return 'x';
            if ((c >= 65 && c <= 90) || (c >= 97 && c <= 122)) return 'l';
            if (c >= 48 && c <= 57) return 'd';

            switch (c)
            {
                case 10: return 'n';
                case 34: return '"';
                case 39: return 'c';
                case 32:
                case 9:
                case 13: return 'e';
                case 47: return '/';
                default: return 's';
            }
        }

        private bool Simbolo()
        {
            string c = ((char)i_caracter).ToString();
            return Simbolos.Contains(c);
        }

        private void Cadena()
        {
            string contenido = "";
            while (true)
            {
                i_caracter = Leer.Read();
                if (i_caracter == -1)
                {
                    Error("Fin de archivo dentro de cadena");
                    break;
                }
                if (i_caracter == 10) Numero_linea++;
                if (i_caracter == 34) break;
                contenido += (char)i_caracter;
            }
            elemento = "cadena";
        }

        private void ErrorLexico(string mensaje)
        {
            Rtbx_salida.AppendText($"Error léxico: {mensaje}, línea {Numero_linea}\n");
            N_errorLexico++;
        }

        private void ErrorLexico(int c)
        {
            Rtbx_salida.AppendText($"Error léxico: carácter inválido '{(char)c}', línea {Numero_linea}\n");
            N_errorLexico++;
        }

        private void Error(string mensaje)
        {
            Rtbx_salida.AppendText($"Error sintáctico: {mensaje}, línea {Numero_linea}\n");
            N_errorSintactico++;
        }

        private void Error(int c)
        {
            Rtbx_salida.AppendText($"Error sintáctico: {(char)c}, línea {Numero_linea}\n");
            N_errorSintactico++;
        }

        private void ErrorS(string token, string mensaje)
        {
            Rtbx_salida.AppendText($"Error sintáctico: {mensaje} (token: {token}), línea {Numero_linea}\n");
            N_errorSintactico++;
        }

        private void Archivo_Libreria(string nombreBase)
        {
            // FIX #5: Se agregó 'd' para que extensiones como ".h2" también sean válidas
            string extension = "";
            i_caracter = Leer.Read();
            while (Tipo_caracter(i_caracter) == 'l' || Tipo_caracter(i_caracter) == 'd')
            {
                extension += (char)i_caracter;
                i_caracter = Leer.Read();
            }
            elemento = "Libreria";
        }

        private void Identificador()
        {
            string contenido = "";
            do
            {
                contenido += (char)i_caracter;
                i_caracter = Leer.Read();
            } while (Tipo_caracter(i_caracter) == 'l' || Tipo_caracter(i_caracter) == 'd');

            if (P_Reservadas.Contains(contenido))
            {
                elemento = contenido;
            }
            else if ((char)i_caracter == '.')
            {
                Archivo_Libreria(contenido);
            }
            else
            {
                elemento = "identificador:" + contenido;  // guardamos el nombre real
            }
        }

        private void Numero()
        {
            string contenido = "";
            do
            {
                contenido += (char)i_caracter;
                i_caracter = Leer.Read();
            } while (Tipo_caracter(i_caracter) == 'd');

            if ((char)i_caracter == '.')
                Numero_Real(contenido);
            else
                elemento = "numero_entero";
        }

        private void Numero_Real(string parteEntera)
        {
            string completo = parteEntera + ".";
            i_caracter = Leer.Read();
            while (Tipo_caracter(i_caracter) == 'd')
            {
                completo += (char)i_caracter;
                i_caracter = Leer.Read();
            }
            elemento = "numero_real";
        }

        private void Caracter()
        {
            int c = Leer.Read();
            if (c == -1)
            {
                Error("Fin de archivo en literal de carácter");
                return;
            }

            // FIX #6: Soporte para secuencias de escape: '\n', '\t', '\\', etc.
            if (c == '\\')
            {
                int escaped = Leer.Read();
                if (escaped == -1)
                {
                    Error("Fin de archivo en secuencia de escape de carácter");
                    return;
                }
            }

            i_caracter = Leer.Read();
            if (i_caracter != 39)
            {
                Error("Falta cierre de carácter (')");
                return;
            }
            elemento = "caracter";
            i_caracter = Leer.Read();
        }

        private void ComentarioLineal()
        {
            i_caracter = Leer.Read();
            while (i_caracter != 10 && i_caracter != -1)
            {
                i_caracter = Leer.Read();
            }
            // FIX #7: El '\n' final del comentario lineal se registra como LF
            // para no perder la numeración de líneas en el archivo .back
            if (i_caracter == 10)
            {
                Numero_linea++;
                Escribir.WriteLine("LF");
                i_caracter = Leer.Read();
            }
            elemento = "";
        }

        private void ComentarioMultilinea()
        {
            i_caracter = Leer.Read();
            bool cerrado = false;

            while (i_caracter != -1)
            {
                if (i_caracter == 10) Numero_linea++;
                if (i_caracter == '*' && Leer.Peek() == '/')
                {
                    Leer.Read();
                    cerrado = true;
                    break;
                }
                i_caracter = Leer.Read();
            }

            if (!cerrado)
                Error("Comentario multilínea sin cerrar");

            i_caracter = Leer.Read();
            elemento = "";
        }

        private void Comentario()
        {
            int siguiente = Leer.Peek();
            if (siguiente == '/') ComentarioLineal();
            else if (siguiente == '*') ComentarioMultilinea();
            else
            {
                elemento = "/";
                i_caracter = Leer.Read();
            }
        }

        private void compilarSoluciónToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Rtbx_salida.Text = "";
            guardar();
            elemento = "";
            N_errorLexico = 0;
            N_errorSintactico = 0;
            Numero_linea = 1;
            archivoback = Path.ChangeExtension(archivo, ".back");

            using (Escribir = new StreamWriter(archivoback))
            using (Leer = new StreamReader(archivo))
            {
                i_caracter = Leer.Read();
                while (i_caracter != -1)
                {
                    elemento = "";
                    switch (Tipo_caracter(i_caracter))
                    {
                        case 'l':
                            Identificador();
                            // FIX: No escribir elemento vacío (ej: después de un comentario)
                            if (elemento != "") Escribir.WriteLine(elemento);
                            break;

                        case 'd':
                            Numero();
                            Escribir.WriteLine(elemento);
                            break;

                        case 's':
                            {
                                char actual = (char)i_caracter;

                                if (actual == '&' && Leer.Peek() == '&')
                                {
                                    Leer.Read();
                                    Escribir.WriteLine("&&");
                                    i_caracter = Leer.Read();
                                    break;
                                }
                                if (actual == '|' && Leer.Peek() == '|')
                                {
                                    Leer.Read();
                                    Escribir.WriteLine("||");
                                    i_caracter = Leer.Read();
                                    break;
                                }

                                if ((actual == '=' || actual == '!' || actual == '<' || actual == '>') && Leer.Peek() == '=')
                                {
                                    Leer.Read();
                                    Escribir.WriteLine(actual.ToString() + "=");
                                    i_caracter = Leer.Read();
                                    break;
                                }

                                // FIX #8: Detectar ++ y -- en el análisis léxico
                                if ((actual == '+' || actual == '-') && Leer.Peek() == actual)
                                {
                                    Leer.Read();
                                    Escribir.WriteLine(actual.ToString() + actual.ToString()); // "++" o "--"
                                    i_caracter = Leer.Read();
                                    break;
                                }

                                string s = actual.ToString();
                                if (Simbolos.Contains(s))
                                {
                                    Escribir.WriteLine(s);
                                    i_caracter = Leer.Read();
                                }
                                else
                                {
                                    ErrorLexico((int)actual);
                                    i_caracter = Leer.Read();
                                }
                                break;
                            }

                        case '"':
                            Cadena();
                            Escribir.WriteLine("cadena");
                            i_caracter = Leer.Read();
                            break;

                        case 'c':
                            Caracter();
                            Escribir.WriteLine(elemento);
                            break;

                        case 'n':
                            Numero_linea++;
                            Escribir.WriteLine("LF");
                            i_caracter = Leer.Read();
                            break;

                        case 'e':
                            i_caracter = Leer.Read();
                            break;

                        case '/':
                            int sig = Leer.Peek();
                            if (sig == '/') ComentarioLineal();
                            else if (sig == '*') ComentarioMultilinea();
                            else
                            {
                                elemento = "/";
                                Escribir.WriteLine(elemento);
                                i_caracter = Leer.Read();
                            }
                            break;

                        default:
                            ErrorLexico(i_caracter);
                            i_caracter = Leer.Read();
                            break;
                    }
                }

                Rtbx_salida.AppendText("\nErrores léxicos detectados: " + N_errorLexico + "\n");
            }

            Analisis_Sintactico();
        }

        private void openFileDialog2_FileOk(object sender, CancelEventArgs e) { }

        private void richTextBox1_TextChanged(object sender, EventArgs e) =>
            compilarSoluciónToolStripMenuItem.Enabled = true;

        private void analisisLexicograficoToolStripMenuItem_Click(object sender, EventArgs e) =>
            compilarSoluciónToolStripMenuItem.Enabled = true;

        public bool Directiva_Include()
        {
            token = Leer.ReadLine();
            switch (token)
            {
                case "<":
                    token = Leer.ReadLine();
                    if (token == "Libreria")
                    {
                        token = Leer.ReadLine();
                        if (token == ">")
                        {
                            token = Leer.ReadLine();
                            return true;
                        }
                        else
                        {
                            Error("Se esperaba '>' después de la librería");
                            N_error++;
                            return false;
                        }
                    }
                    else
                    {
                        Error($"Se esperaba librería en la línea {Numero_linea}");
                        N_error++;
                        return false;
                    }

                case "cadena":
                    token = Leer.ReadLine();
                    return true;

                default:
                    Error($"Error en la librería, línea {Numero_linea}");
                    N_error++;
                    return false;
            }
        }

        // ----------------- EXPRESIONES -----------------

        private void Expresion()
        {
            bool ok = ExpOr();
            if (!ok)
            {
                ErrorS(token, "Se esperaba una expresión válida");
            }
        }

        private bool ExpOr()
        {
            if (!ExpAnd()) return false;
            while (token == "||")
            {
                token = Leer.ReadLine();
                if (!ExpAnd()) { ErrorS(token, "Se esperaba expresión después de '||'"); return false; }
            }
            return true;
        }

        private bool ExpAnd()
        {
            if (!ExpEquality()) return false;
            while (token == "&&")
            {
                token = Leer.ReadLine();
                if (!ExpEquality()) { ErrorS(token, "Se esperaba expresión después de '&&'"); return false; }
            }
            return true;
        }

        private bool ExpEquality()
        {
            if (!ExpRel()) return false;
            while (token == "==" || token == "!=")
            {
                token = Leer.ReadLine();
                if (!ExpRel()) { ErrorS(token, "Se esperaba expresión después del operador de igualdad"); return false; }
            }
            return true;
        }

        private bool ExpRel()
        {
            if (!ExpAdd()) return false;
            while (token == "<" || token == ">" || token == "<=" || token == ">=")
            {
                token = Leer.ReadLine();
                if (!ExpAdd()) { ErrorS(token, "Se esperaba expresión después del operador relacional"); return false; }
            }
            return true;
        }

        private bool ExpAdd()
        {
            if (!ExpMul()) return false;
            while (token == "+" || token == "-")
            {
                token = Leer.ReadLine();
                if (!ExpMul()) { ErrorS(token, "Se esperaba expresión después de '+' o '-'"); return false; }
            }
            return true;
        }

        private bool ExpMul()
        {
            if (!ExpUnary()) return false;
            while (token == "*" || token == "/" || token == "%")
            {
                token = Leer.ReadLine();
                if (!ExpUnary()) { ErrorS(token, "Se esperaba expresión después de '*', '/' o '%'"); return false; }
            }
            return true;
        }

        private bool ExpUnary()
        {
            if (token == "+" || token == "-" || token == "!")
            {
                token = Leer.ReadLine();
                return ExpUnary();
            }
            return ExpPrimary();
        }

        private bool ExpPrimary()
        {
            if (token == "numero_entero" || token == "numero_real" ||
                token == "cadena" || token == "true" || token == "false" ||
                token == "caracter") // FIX #9: 'caracter' es un literal válido en expresiones
            {
                token = Leer.ReadLine();
                return true;
            }

            if (EsIdentificador(token))
            {
                token = Leer.ReadLine();

                if (token == "(") // llamada a función
                {
                    token = Leer.ReadLine();
                    if (token != ")")
                    {
                        if (!ExpresionInterna()) return false;
                        while (token == ",")
                        {
                            token = Leer.ReadLine();
                            if (!ExpresionInterna()) return false;
                        }
                    }
                    if (token != "") { ErrorS(token, "Se esperaba ')'"); return false; }
                    token = Leer.ReadLine();
                    return true;
                }

                if (token == "[") // indexación de arreglo
                {
                    token = Leer.ReadLine();
                    if (!ExpresionInterna()) return false;
                    if (token != "]") { ErrorS(token, "Se esperaba ']'"); return false; }
                    token = Leer.ReadLine();
                    return true;
                }

                // FIX #10: Postfijo ++ y -- dentro de expresiones (ej: return i++; arr[i++])
                if (token == "++" || token == "--")
                {
                    token = Leer.ReadLine();
                }

                return true;
            }

            if (token == "(")
            {
                token = Leer.ReadLine();
                if (!ExpresionInterna()) return false;
                if (token != ")") { ErrorS(token, "Se esperaba ')'"); return false; }
                token = Leer.ReadLine();
                return true;
            }

            ErrorS(token, "Se esperaba un operando");
            return false;
        }

        private bool ExpresionInterna() => ExpOr();

        public void Directiva_Procesador()
        {
            token = Leer.ReadLine();
            switch (token)
            {
                case "include":
                    Directiva_Include();
                    break;

                // FIX #11: Directivas como define, pragma, etc. ignoraban tokens correctamente
                // pero se consumía un token de más. Ahora solo se salta la línea entera.
                case "define":
                case "pragma":
                case "ifndef":
                case "ifdef":
                case "endif":
                default:
                    token = Leer.ReadLine(); // saltar el resto de la directiva
                    break;
            }
        }

        public void Identificar_Tipo()
        {
            token = Leer.ReadLine();
        }

        public void Cabecera()
        {
            while (token != null)
            {
                switch (token)
                {
                    case "LF":
                        Numero_linea++;
                        token = Leer.ReadLine();
                        break;
                    case "#":
                        Directiva_Procesador();
                        break;
                    case "int":
                    case "float":
                    case "char":
                    case "double":
                    case "void":
                        return;
                    default:
                        token = Leer.ReadLine();
                        break;
                }
            }
        }

        private void Analisis_Sintactico()
        {
            try
            {
                N_error = 0;
                Numero_linea = 1;
                TablaElementos.Clear();
                FuncionActual = null;
                // FIX #12: Usar 'using' para garantizar cierre del StreamReader incluso si hay excepción
                using (Leer = new StreamReader(archivoback))
                {
                    token = Leer.ReadLine();

                    Cabecera();
                    while (token != null)
                    {
                        switch (token)
                        {
                            case "int":
                            case "float":
                            case "char":
                            case "double":
                            case "void":
                                Declaracion();
                                break;
                            case "LF":
                                Numero_linea++;
                                token = Leer.ReadLine();
                                break;
                            case "}":
                                ErrorS(token, "'}' encontrado sin bloque que cerrar");
                                token = Leer.ReadLine();
                                break;
                            default:
                                if (EsIdentificador(token) || token == "return" ||
                                    token == "if" || token == "for" || token == "while")
                                {
                                    ErrorS(token, "Instrucción o declaración fuera de función o bloque");
                                }
                                token = Leer.ReadLine();
                                break;
                        }
                    }
                }

                Rtbx_salida.AppendText("\nErrores sintácticos detectados: " + N_errorSintactico + "\n");
                MostrarTablaElementos();
            }
            catch (Exception ex)
            {
                Rtbx_salida.AppendText($"\nError en análisis sintáctico: {ex.Message}\n");
            }
        }

        // ─── Muestra la tabla de elementos en Rtbx_salida ────────────────────
        private void MostrarTablaElementos()
        {
            if (TablaElementos.Count == 0)
            {
                Rtbx_salida.AppendText("\n[Tabla de elementos vacía]\n");
                return;
            }

            // Anchos de columna
            int wCat = 10;
            int wTipo = 8;
            int wNom = 20;
            int wLin = 6;

            string sep = new string('-', wCat + wTipo + wNom + wLin + 7);

            string encabezado =
                "\n" + "TABLA DE ELEMENTOS".PadLeft((sep.Length / 2) + 9) + "\n" +
                sep + "\n" +
                "| " + "Categoría".PadRight(wCat) +
                " | " + "Tipo".PadRight(wTipo) +
                " | " + "Nombre".PadRight(wNom) +
                " | " + "Línea".PadLeft(wLin) + " |" +
                "\n" + sep;

            Rtbx_salida.AppendText(encabezado + "\n");

            foreach (var e in TablaElementos)
            {
                string fila =
                    "| " + e.Categoria.PadRight(wCat) +
                    " | " + e.Tipo.PadRight(wTipo) +
                    " | " + e.Nombre.PadRight(wNom) +
                    " | " + e.Linea.ToString().PadLeft(wLin) + " |";
                Rtbx_salida.AppendText(fila + "\n");
            }

            Rtbx_salida.AppendText(sep + "\n");
            Rtbx_salida.AppendText($"Total: {TablaElementos.Count} elemento(s) registrado(s).\n");
        }

        private void Declaracion()
        {
            switch (token)
            {
                case "int":
                case "float":
                case "char":
                case "double":
                case "void":
                    TipoActual = token;
                    token = Leer.ReadLine();

                    if (EsIdentificador(token))
                    {
                        string nombreReal = GetNombreId(token);
                        string siguiente = Leer.ReadLine();

                        if (siguiente == "(")
                        {
                            // Función — Dec_Funcion la registra con nombre real
                            token = siguiente;
                            Dec_Funcion(nombreReal);
                        }
                        else
                        {
                            // Variable global
                            TablaElementos.Add(new ElementoTabla
                            {
                                Categoria = "Variable",
                                Tipo = TipoActual,
                                Nombre = nombreReal,
                                Linea = Numero_linea
                            });
                            token = siguiente;
                            Dec_VGlobal();
                        }
                    }
                    else
                    {
                        ErrorS(token, "Se esperaba identificador después del tipo de dato");
                    }
                    break;

                default:
                    ErrorS(token, "Declaración global inválida");
                    break;
            }
        }

        private void Dec_VGlobal()
        {
            switch (token)
            {
                case "=":
                    token = Leer.ReadLine();

                    if (token == "cadena" || token == "true" || token == "false" || token == "caracter")
                    {
                        token = Leer.ReadLine();
                        if (token == ";")
                            token = Leer.ReadLine();
                        else
                        {
                            ErrorS(token, "Se esperaba ';' al final de la inicialización");
                            while (token != null && token != ";") token = Leer.ReadLine();
                            if (token == ";") token = Leer.ReadLine();
                        }
                        break;
                    }

                    Expresion();
                    if (token == ";")
                        token = Leer.ReadLine();
                    else
                    {
                        ErrorS(token, "Se esperaba ';' al final de la inicialización");
                        while (token != null && token != ";" &&
                               token != "int" && token != "float" && token != "char" &&
                               token != "double" && token != "void")
                            token = Leer.ReadLine();
                        if (token == ";") token = Leer.ReadLine();
                    }
                    break;

                case "[":
                    D_Arreglos();
                    break;

                case ";":
                    token = Leer.ReadLine();
                    break;

                default:
                    ErrorS(token, "Declaración global inválida. Se esperaba ';', '=' o '['");
                    while (token != null && token != ";" && token != "int" && token != "float" &&
                           token != "char" && token != "double" && token != "void")
                        token = Leer.ReadLine();
                    if (token == ";") token = Leer.ReadLine();
                    break;
            }
        }

        public void Dec_Funcion(string nombreFuncion = "?")
        {
            if (token != "(")
            {
                ErrorS(token, "Se esperaba '(' al inicio de la lista de parámetros de la función");
                return;
            }

            token = Leer.ReadLine();

            HashSet<string> tipos = new HashSet<string> { "int", "float", "double", "char", "void" };
            bool errorDetectado = false;
            List<string> listaParams = new List<string>(); // para la tabla
            string tipoParam = "";

            while (token != null && token != ")")
            {
                if (token == "LF") { Numero_linea++; token = Leer.ReadLine(); continue; }

                if (tipos.Contains(token))
                {
                    tipoParam = token;
                    token = Leer.ReadLine();

                    // Parámetros con puntero (int *p)
                    if (token == "*") { tipoParam += "*"; token = Leer.ReadLine(); }

                    if (EsIdentificador(token))
                    {
                        string nomParam = GetNombreId(token);
                        token = Leer.ReadLine();

                        // Parámetros arreglo (int arr[])
                        if (token == "[")
                        {
                            tipoParam += "[]";
                            token = Leer.ReadLine();
                            if (token == "]")
                                token = Leer.ReadLine();
                            else
                            {
                                ErrorS(token, "Se esperaba ']' en parámetro arreglo");
                                errorDetectado = true;
                                break;
                            }
                        }

                        listaParams.Add($"{tipoParam} {nomParam}");

                        if (token == ",") { token = Leer.ReadLine(); continue; }
                        else if (token == ")") { break; }
                        else if (token == "LF") { Numero_linea++; token = Leer.ReadLine(); continue; }
                        else
                        {
                            ErrorS(token, "Se esperaba ',' o ')' después del parámetro");
                            errorDetectado = true;
                            break;
                        }
                    }
                    else
                    {
                        ErrorS(token ?? "EOF", "Se esperaba identificador en la lista de parámetros");
                        errorDetectado = true;
                        break;
                    }
                }
                else
                {
                    ErrorS(token, "Parámetro inválido en la declaración de función");
                    errorDetectado = true;
                    while (token != null && token != ")" && token != "{" && token != "}")
                        token = Leer.ReadLine();
                    break;
                }
            }

            // Registrar la función en la tabla de elementos
            TablaElementos.Add(new ElementoTabla
            {
                Categoria = "Funcion",
                Tipo = TipoActual ?? "?",
                Nombre = nombreFuncion,
                Linea = Numero_linea
            });

            // Establecer scope local para variables declaradas dentro
            FuncionActual = nombreFuncion;

            if (errorDetectado)
            {
                if (token != null && token != ")")
                    while (token != null && token != ")" && token != "{" && token != "}")
                        token = Leer.ReadLine();
            }

            if (token == ")")
            {
                token = Leer.ReadLine();

                while (token == "LF") { Numero_linea++; token = Leer.ReadLine(); }

                if (token == ";") { token = Leer.ReadLine(); return; }

                if (token == "{")
                {
                    int nivelLlaves = 1;
                    token = Leer.ReadLine();

                    while (token != null && nivelLlaves > 0)
                    {
                        if (token == "LF") { Numero_linea++; token = Leer.ReadLine(); continue; }
                        if (token == "{") { nivelLlaves++; token = Leer.ReadLine(); continue; }
                        if (token == "}") { nivelLlaves--; token = Leer.ReadLine(); continue; }

                        if (EsTipo(token)) { Declaracion_Local(); continue; }

                        if (EsIdentificador(token))
                        {
                            token = Leer.ReadLine();

                            if (token == "(")
                            {
                                int nivelPar = 1;
                                token = Leer.ReadLine();
                                while (token != null && nivelPar > 0)
                                {
                                    if (token == "(") nivelPar++;
                                    else if (token == ")") nivelPar--;
                                    token = Leer.ReadLine();
                                }
                                if (token != ";") ErrorS(token, "Se esperaba ';' después de la llamada a función");
                                else token = Leer.ReadLine();
                                continue;
                            }

                            if (token == "=" || token == "++" || token == "--")
                            {
                                Asignacion();
                                continue;
                            }

                            ErrorS(token, "Instrucción inválida con identificador");
                            continue;
                        }

                        if (token == "return")
                        {
                            token = Leer.ReadLine();
                            if (token != ";") Expresion();
                            if (token == ";") token = Leer.ReadLine();
                            else
                            {
                                ErrorS(token, "Se esperaba ';' después de return");
                                while (token != null && token != ";") token = Leer.ReadLine();
                                if (token == ";") token = Leer.ReadLine();
                            }
                            continue;
                        }

                        if (token == "if" || token == "while" || token == "for" ||
                            token == "switch" || token == "do")
                        {
                            Sentencia();
                            continue;
                        }

                        token = Leer.ReadLine();
                    }

                    if (nivelLlaves != 0)
                        ErrorS(token ?? "EOF", "La función no cerró correctamente con '}'");

                    FuncionActual = null; // salimos del scope de la función
                    return;
                }

                ErrorS(token ?? "EOF", "Se esperaba '{' o ';' después de la lista de parámetros de la función");
                return;
            }
            else
            {
                ErrorS(token ?? "EOF", "No se cerró la lista de parámetros con ')'");
                return;
            }
        }

        private void Declaracion_Local()
        {
            string tipoLocal = token; // guardar tipo antes de consumirlo
            token = Leer.ReadLine();

            if (!EsIdentificador(token))
            {
                ErrorS(token, "Se esperaba identificador en declaración local");
                return;
            }

            string nombreLocal = GetNombreId(token);

            // Registrar variable local en la tabla de elementos
            TablaElementos.Add(new ElementoTabla
            {
                Categoria = "Variable",
                Tipo = tipoLocal,
                Nombre = nombreLocal,
                Linea = Numero_linea
            });

            token = Leer.ReadLine();
            Dec_VGlobal();
        }

        private static bool EsEntero(string t) => int.TryParse(t, out _);

        private static bool EsReal(string t) =>
            double.TryParse(t, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out _);

        // ASIGNACIONES
        private void Asignacion()
        {
            // El léxico ahora emite "++" y "--" como tokens únicos (FIX #8)
            if (token == "++" || token == "--")
            {
                token = Leer.ReadLine();
                if (token == ";")
                    token = Leer.ReadLine();
                else
                    ErrorS(token, $"Se esperaba ';' después de '{token}'");
                return;
            }

            if (token != "=")
            {
                ErrorS(token, "Se esperaba '=' en la asignación");
                return;
            }

            token = Leer.ReadLine();
            Expresion();

            if (token != ";")
            {
                ErrorS(token, "Se esperaba ';' al final de la asignación");
                while (token != null && token != ";") token = Leer.ReadLine();
            }

            if (token == ";") token = Leer.ReadLine();
        }

        public void Bloque_inicializacion() { }

        private void D_Arreglos()
        {
            bool errorDetectado = false;

            while (token == "[")
            {
                token = Leer.ReadLine();

                if (token == "]") { token = Leer.ReadLine(); continue; }

                if (EsIdentificador(token) || token == "numero_entero" || EsEntero(token))
                {
                    token = Leer.ReadLine();

                    if (token == "]") { token = Leer.ReadLine(); continue; }
                    else
                    {
                        ErrorS(token, "Falta ']' para cerrar la dimensión del arreglo");
                        errorDetectado = true;
                        while (token != null && token != ";" && token != "=" &&
                               token != "[" && token != "{" && token != "}")
                            token = Leer.ReadLine();
                        break;
                    }
                }
                else
                {
                    ErrorS(token, "Se esperaba número o identificador dentro de la dimensión del arreglo");
                    errorDetectado = true;
                    while (token != null && token != ";" && token != "=" &&
                           token != "[" && token != "{" && token != "}")
                        token = Leer.ReadLine();
                    break;
                }
            }

            if (errorDetectado)
            {
                if (token != null && token != ";")
                    while (token != null && token != ";" && token != "{" && token != "}")
                        token = Leer.ReadLine();
                if (token == ";") token = Leer.ReadLine();
                return;
            }

            if (token == ";") { token = Leer.ReadLine(); return; }

            if (token == "=")
            {
                token = Leer.ReadLine();

                if (token == null || token == ";" || token == "LF")
                {
                    ErrorS(token ?? "EOF", "Se esperaba inicialización después de '='");
                    return;
                }

                if (token == "cadena")
                {
                    token = Leer.ReadLine();
                    if (token == ";") token = Leer.ReadLine();
                    else ErrorS(token, "Se esperaba ';' después de inicialización de arreglo con cadena");
                    return;
                }

                if (token == "{")
                {
                    int llaves = 1;
                    while ((token = Leer.ReadLine()) != null)
                    {
                        if (token == "{") llaves++;
                        if (token == "}") llaves--;
                        if (llaves == 0) break;
                    }
                    if (llaves != 0)
                        ErrorS(token ?? "EOF", "Inicialización de arreglo sin '}' de cierre");
                    token = Leer.ReadLine();
                    return;
                }

                ErrorS(token, "Inicialización de arreglo inválida");
                while (token != null && token != ";") token = Leer.ReadLine();
                if (token == ";") token = Leer.ReadLine();
                return;
            }

            ErrorS(token, "Se esperaba ';' o '=' después de la declaración del arreglo");
            while (token != null && token != ";") token = Leer.ReadLine();
            if (token == ";") token = Leer.ReadLine();
        }

        // Condiciones y bucles
        public void Sentencia()
        {
            while (token == "LF") { Numero_linea++; token = Leer.ReadLine(); }

            if (token == "if") { Sentencia_If(); return; }
            if (token == "while") { Sentencia_While(); return; }
            if (token == "do") { Sentencia_DoWhile(); return; }
            if (token == "for") { Sentencia_For(); return; }
            if (token == "switch") { Sentencia_Switch(); return; }

            // FIX #15: 'return' dentro de Sentencia() — antes no estaba contemplado aquí
            if (token == "return")
            {
                token = Leer.ReadLine();
                if (token != ";") Expresion();
                if (token == ";") token = Leer.ReadLine();
                else
                {
                    ErrorS(token, "Se esperaba ';' después de return");
                    while (token != null && token != ";") token = Leer.ReadLine();
                    if (token == ";") token = Leer.ReadLine();
                }
                return;
            }

            if (EsIdentificador(token))
            {
                token = Leer.ReadLine();

                if (token == "(")
                {
                    int nivelPar = 1;
                    token = Leer.ReadLine();
                    while (token != null && nivelPar > 0)
                    {
                        if (token == "(") nivelPar++;
                        else if (token == ")") nivelPar--;
                        token = Leer.ReadLine();
                    }
                    if (token != ";") { ErrorS(token, "Se esperaba ';' después de la llamada a función"); return; }
                    token = Leer.ReadLine();
                    return;
                }

                if (token == "++")
                {
                    token = Leer.ReadLine();
                    if (token == ";") { token = Leer.ReadLine(); return; }
                    ErrorS(token, "Se esperaba ';' después de ++");
                    return;
                }

                if (token == "--")
                {
                    token = Leer.ReadLine();
                    if (token == ";") { token = Leer.ReadLine(); return; }
                    ErrorS(token, "Se esperaba ';' después de --");
                    return;
                }

                if (token == "=")
                {
                    token = Leer.ReadLine();
                    Expresion();
                    if (token == ";") { token = Leer.ReadLine(); return; }
                    ErrorS(token, "Se esperaba ';' en la asignación");
                    return;
                }

                // FIX #16: Asignación a elemento de arreglo como sentencia: arr[i] = valor;
                if (token == "[")
                {
                    token = Leer.ReadLine();
                    if (!ExpresionInterna()) { ErrorS(token, "Índice inválido en arreglo"); return; }
                    if (token != "]") { ErrorS(token, "Se esperaba ']'"); return; }
                    token = Leer.ReadLine();

                    if (token == "=")
                    {
                        token = Leer.ReadLine();
                        Expresion();
                        if (token == ";") { token = Leer.ReadLine(); return; }
                        ErrorS(token, "Se esperaba ';' después de asignación a arreglo");
                        return;
                    }
                    ErrorS(token, "Se esperaba '=' después del índice del arreglo");
                    return;
                }

                ErrorS(token, "Sentencia inválida con identificador");
                return;
            }

            ErrorS(token, "Sentencia no reconocida");
            token = Leer.ReadLine();
        }

        // IF
        private void Sentencia_If()
        {
            token = Leer.ReadLine();
            if (token != "(") { ErrorS(token, "Se esperaba '(' después de if"); return; }

            token = Leer.ReadLine();
            Expresion();

            if (token != ")") { ErrorS(token, "Se esperaba ')' al final de la condición del if"); return; }
            token = Leer.ReadLine();

            Procesar_Bloque();

            // FIX #17: Soporte para else-if encadenado (else if (...) {...})
            while (token == "else")
            {
                token = Leer.ReadLine();
                if (token == "if")
                    Sentencia_If();
                else
                    Procesar_Bloque();
            }
        }

        // WHILE
        private void Sentencia_While()
        {
            token = Leer.ReadLine();
            if (token != "(") { ErrorS(token, "Se esperaba '(' después de while"); return; }

            token = Leer.ReadLine();
            Expresion();

            if (token != ")") { ErrorS(token, "Se esperaba ')'"); return; }
            token = Leer.ReadLine();

            Procesar_Bloque();
        }

        // DO-WHILE
        private void Sentencia_DoWhile()
        {
            token = Leer.ReadLine();
            Procesar_Bloque();

            if (token != "while") { ErrorS(token, "Se esperaba 'while' después del bloque do"); return; }

            token = Leer.ReadLine();
            if (token != "(") { ErrorS(token, "Se esperaba '(' en condición del do-while"); return; }

            int nivelPar = 1;
            token = Leer.ReadLine();
            while (token != null && nivelPar > 0)
            {
                if (token == "(") nivelPar++;
                else if (token == ")") nivelPar--;
                token = Leer.ReadLine();
            }

            if (token != ";") ErrorS(token, "Se esperaba ';' al final del do-while");
            else token = Leer.ReadLine();
        }

        // FOR
        private void Sentencia_For()
        {
            token = Leer.ReadLine();
            if (token != "(") { ErrorS(token, "Se esperaba '(' después de for"); return; }

            token = Leer.ReadLine();

            // --- INICIALIZACIÓN ---
            if (token == ";")
            {
                // FIX #1A: Inicialización vacía — avanzar correctamente a la condición
                token = Leer.ReadLine();
            }
            else if (EsIdentificador(token))
            {
                // FIX #1B: Asignacion() ya consume '=', expresión y ';'
                // Leemos el operador y llamamos a Asignacion()
                token = Leer.ReadLine();
                Asignacion();
                // token ya apunta al primer token de la condición
            }
            else if (EsTipo(token))
            {
                token = Leer.ReadLine();
                if (token != "identificador")
                {
                    ErrorS(token, "Se esperaba identificador después del tipo en el for");
                    return;
                }

                token = Leer.ReadLine();
                if (token == "=")
                {
                    token = Leer.ReadLine();
                    // FIX: Antes solo aceptaba "numero_entero". Ahora acepta cualquier valor válido.
                    if (token != "numero_entero" && token != "numero_real" && token != "identificador")
                    {
                        ErrorS(token, "Se esperaba valor en inicialización del for");
                        return;
                    }
                    token = Leer.ReadLine();
                }

                if (token != ";") { ErrorS(token, "Se esperaba ';' después de declaración en el for"); return; }
                token = Leer.ReadLine(); // avanzar a la condición
            }
            else
            {
                ErrorS(token, "Inicialización inválida en for");
                return;
            }

            // --- CONDICIÓN ---
            if (token == ";")
            {
                // condición vacía
            }
            else
            {
                Expresion();
                if (token != ";") { ErrorS(token, "Se esperaba ';' después de condición en el for"); return; }
            }

            token = Leer.ReadLine();

            // --- INCREMENTO ---
            if (token == ")")
            {
                // incremento vacío
            }
            else if (EsIdentificador(token))
            {
                token = Leer.ReadLine();

                // El léxico ahora emite "++" y "--" como tokens únicos (FIX #8)
                if (token == "++")
                {
                    token = Leer.ReadLine();
                }
                else if (token == "--")
                {
                    token = Leer.ReadLine();
                }
                // Incremento con asignación: i = i + 1
                else if (token == "=")
                {
                    token = Leer.ReadLine();
                    if (!ExpOr()) { ErrorS(token, "Expresión inválida en incremento del for"); return; }
                }
                else
                {
                    ErrorS(token, "Incremento inválido en for");
                    return;
                }

                if (token != ")") { ErrorS(token, "Se esperaba ')' al cerrar la cabecera del for"); return; }
            }
            else
            {
                ErrorS(token, "Incremento inválido en for");
                return;
            }

            token = Leer.ReadLine();
            Procesar_Bloque();
        }

        private bool EsTipo(string t) =>
            t == "int" || t == "float" || t == "char" || t == "double" || t == "void";

        // Verifica si el token es un identificador (puede ser "identificador" o "identificador:nombre")
        private bool EsIdentificador(string t) =>
            t != null && (t == "identificador" || t.StartsWith("identificador:"));

        // Extrae el nombre real del token identificador
        private string GetNombreId(string t)
        {
            if (t == null) return "?";
            if (t.StartsWith("identificador:")) return t.Substring("identificador:".Length);
            return "?";
        }

        private void Sentencia_Switch()
        {
            token = Leer.ReadLine();
            if (token != "(") { ErrorS(token, "Se esperaba '(' después de switch"); return; }

            token = Leer.ReadLine();

            // FIX #18: Switch acepta cualquier expresión, no solo un identificador simple
            if (!ExpresionInterna()) { ErrorS(token, "Se esperaba expresión dentro del switch"); return; }

            if (token != ")") { ErrorS(token, "Se esperaba ')'"); return; }

            token = Leer.ReadLine();

            // FIX #19: Saltar LF antes de '{'
            while (token == "LF") { Numero_linea++; token = Leer.ReadLine(); }

            if (token != "{") { ErrorS(token, "Se esperaba '{' en switch"); return; }

            token = Leer.ReadLine();

            while (token != null && token != "}")
            {
                if (token == "LF") { token = Leer.ReadLine(); continue; }

                if (token == "case")
                {
                    token = Leer.ReadLine();
                    if (token != "numero_entero" && token != "caracter")
                    {
                        ErrorS(token, "Se esperaba constante en case");
                        return;
                    }

                    token = Leer.ReadLine();
                    if (token != ":") { ErrorS(token, "Falta ':' en case"); return; }

                    token = Leer.ReadLine();

                    while (token != null && token != "case" && token != "default" && token != "}")
                    {
                        if (token == "LF") { token = Leer.ReadLine(); continue; }

                        if (token == "break")
                        {
                            token = Leer.ReadLine();
                            if (token != ";") { ErrorS(token, "Se esperaba ';' después de break"); return; }
                            token = Leer.ReadLine();
                            break;
                        }

                        Sentencia();
                    }
                    continue;
                }

                if (token == "default")
                {
                    token = Leer.ReadLine();
                    if (token != ":") { ErrorS(token, "Falta ':' en default"); return; }

                    token = Leer.ReadLine();

                    while (token != null && token != "}")
                    {
                        if (token == "LF") { token = Leer.ReadLine(); continue; }

                        if (token == "break")
                        {
                            token = Leer.ReadLine();
                            if (token != ";") { ErrorS(token, "Se esperaba ';' después de break"); return; }
                            token = Leer.ReadLine();
                            break;
                        }

                        Sentencia();
                    }
                    continue;
                }

                ErrorS(token, "Se esperaba 'case' o 'default' en switch");
                return;
            }

            if (token == "}") token = Leer.ReadLine();
        }

        private void Procesar_Bloque()
        {
            while (token == "LF") { Numero_linea++; token = Leer.ReadLine(); }

            if (token == "break")
            {
                ErrorS(token, "'break' fuera de switch o ciclo");
                token = Leer.ReadLine();
                return;
            }

            if (token == "{")
            {
                int nivel = 1;
                token = Leer.ReadLine();

                while (token != null && nivel > 0)
                {
                    if (token == "LF") { Numero_linea++; token = Leer.ReadLine(); continue; }
                    if (token == "{") { nivel++; token = Leer.ReadLine(); continue; }
                    if (token == "}") { nivel--; token = Leer.ReadLine(); continue; }

                    Sentencia();
                }
            }
            else
            {
                Sentencia();
            }
        }

        private void Rtbx_salida_TextChanged(object sender, EventArgs e) { }

        private void compilarToolStripMenuItem_Click(object sender, EventArgs e) { }

        // FIX #20: definicion_de_funcion() era código duplicado de Dec_Funcion() y nunca se llamaba.
        // Se eliminó para evitar confusión (dead code).
    }
}