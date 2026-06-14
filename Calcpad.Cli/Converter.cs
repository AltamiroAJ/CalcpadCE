using Calcpad.OpenXml;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Calcpad.Cli
{
    internal class Converter
    {
        private readonly StringBuilder _sb = new();
        private readonly string _htmlWorksheet;
        private readonly bool _isSilent;
        private readonly bool _isBodyOnly;

        internal Converter(bool isSilent, bool isBodyOnly = false)
        {
            var appUrl = $"file:///{Program.AppPath.Replace("\\", "/")}doc/";
            var templatePath =  $"{Program.AppPath}doc{Path.DirectorySeparatorChar}template{Program.AddCultureExt("html")}";
            _htmlWorksheet = File.ReadAllText(templatePath).Replace("jquery", appUrl + "jquery");
            _isSilent = isSilent;
            _isBodyOnly = isBodyOnly;
        }

        internal void ToHtml(string html, string path)
        {
            if (_isBodyOnly)
                File.WriteAllText(path, $"<div class=\"calcpad-output\">{html}</div>");
            else
            {
                File.WriteAllText(path, HtmlApplyWorksheet(html));
                if (!_isSilent && File.Exists(path))
                    Run(path);
            }
        }

        internal void ToOpenXml(string html, string path, List<string> expressions)
        {
            html = GetHtmlData(HtmlApplyWorksheet(html));
            new OpenXmlWriter(expressions).Convert(html, path);
            if (!_isSilent && File.Exists(path))
                Run(path);
        }
        internal void ToPdf(string html, string path)
        {
            var htmlFile = Path.ChangeExtension(path, ".html");
            File.WriteAllText(htmlFile, HtmlApplyWorksheet(html));

            string wkhtmltopdfPath;

            if (OperatingSystem.IsWindows())
            {
                wkhtmltopdfPath = Program.AppPath + "wkhtmltopdf.exe";
            }
            else
            {
                wkhtmltopdfPath = "/usr/bin/wkhtmltopdf";

                if (!File.Exists("/usr/bin/wkhtmltopdf"))
                {
                    throw new DirectoryNotFoundException("wkhtmltopdf not found.");
                }
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = wkhtmltopdfPath
            };
            const string s = " --enable-local-file-access --disable-smart-shrinking --page-size A4  --margin-bottom 15 --margin-left 15 --margin-right 10 --margin-top 15 ";
            if (htmlFile.Contains(' ', StringComparison.Ordinal))
                startInfo.Arguments = s + '\"' + htmlFile + "\" \"" + path + '\"';
            else
                startInfo.Arguments = s + htmlFile + " " + path;

            startInfo.UseShellExecute = true;
            startInfo.WindowStyle = ProcessWindowStyle.Hidden;
            var process = Process.Start(startInfo);
            process?.WaitForExit();

            File.Delete(htmlFile);
            if (!_isSilent && File.Exists(path))
                Run(path);
        }

        internal void ToTeX(string html, string path)
        {
            var texContent = ConvertHtmlToTeX(html);
            File.WriteAllText(path, texContent);
            if (!_isSilent && File.Exists(path))
                Run(path);
        }

        private static string ConvertHtmlToTeX(string html)
        {
            var sb = new StringBuilder(2000);
            
            // Cabeçalho do documento LaTeX
            sb.AppendLine(@"\documentclass[11pt,a4paper]{article}");
            sb.AppendLine(@"\usepackage[utf8]{inputenc}");
            sb.AppendLine(@"\usepackage[T1]{fontenc}");
            sb.AppendLine(@"\usepackage{amsmath}");
            sb.AppendLine(@"\usepackage{amsfonts}");
            sb.AppendLine(@"\usepackage{amssymb}");
            sb.AppendLine(@"\usepackage{graphicx}");
            sb.AppendLine(@"\usepackage{geometry}");
            sb.AppendLine(@"\geometry{left=2.5cm,right=2.5cm,top=2.5cm,bottom=2.5cm}");
            sb.AppendLine(@"\usepackage{hyperref}");
            sb.AppendLine(@"\hypersetup{colorlinks=true,linkcolor=blue,urlcolor=blue}");
            sb.AppendLine(@"\title{Calcpad Worksheet}");
            sb.AppendLine(@"\author{}");
            sb.AppendLine(@"\date{}");
            sb.AppendLine(@"\begin{document}");
            sb.AppendLine(@"\maketitle");
            sb.AppendLine();
            
            // Processar o HTML para converter para LaTeX
            string texBody = ConvertHtmlBodyToTeX(html);
            sb.Append(texBody);
            
            sb.AppendLine();
            sb.AppendLine(@"\end{document}");
            
            return sb.ToString();
        }

        private static string ConvertHtmlBodyToTeX(string html)
        {
            var result = html;
            
            // Remover tags HTML não essenciais e scripts
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<script[^>]*>[\s\S]*?</script>", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<style[^>]*>[\s\S]*?</style>", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            
            // Converter equações (assumindo que estão em formato MathML ou HTML especial)
            // Substituir tags de equação por ambientes math do LaTeX
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<span class=""eq"">([\s\S]*?)</span>", @"$$\1$$");
            
            // Converter headings
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<h1[^>]*>(.*?)</h1>", @"\section{$1}", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<h2[^>]*>(.*?)</h2>", @"\subsection{$1}", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<h3[^>]*>(.*?)</h3>", @"\subsubsection{$1}", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            
            // Converter parágrafos
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<p[^>]*>(.*?)</p>", @"$1\n\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            
            // Converter listas
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<ul[^>]*>(.*?)</ul>", @"\begin{itemize}\n$1\n\end{itemize}", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<ol[^>]*>(.*?)</ol>", @"\begin{enumerate}\n$1\n\end{enumerate}", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<li[^>]*>(.*?)</li>", @"\item $1", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            
            // Converter negrito e itálico
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<b[^>]*>(.*?)</b>", @"\\textbf{$1}", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<strong[^>]*>(.*?)</strong>", @"\\textbf{$1}", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<i[^>]*>(.*?)</i>", @"\\textit{$1}", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<em[^>]*>(.*?)</em>", @"\\textit{$1}", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            
            // Remover tags restantes
            result = System.Text.RegularExpressions.Regex.Replace(result, @"<[^>]+>", "");
            
            // Escapar caracteres especiais do LaTeX
            result = EscapeLaTeXSpecialChars(result);
            
            return result;
        }

        private static string EscapeLaTeXSpecialChars(string text)
        {
            // Escapar caracteres especiais do LaTeX
            text = text.Replace("\\", "\\textbackslash{}");
            text = text.Replace("{", "\\{");
            text = text.Replace("}", "\\}");
            text = text.Replace("$", "\\$");
            text = text.Replace("&", "\\&");
            text = text.Replace("%", "\\%");
            text = text.Replace("#", "\\#");
            text = text.Replace("_", "\\_");
            text = text.Replace("^", "\\^{}");
            text = text.Replace("~", "\\textasciitilde{}");
            return text;
        }

        private static void Run(string fileName)
        {
            Process process = new()
            {
                StartInfo = new ProcessStartInfo(fileName)
                {
                    UseShellExecute = true
                }
            };
            process.Start();
        }

        private string HtmlApplyWorksheet(string s)
        {

            _sb.Append(_htmlWorksheet);
            _sb.Append(s);
            _sb.Append(" </body></html>");
            return _sb.ToString();
        }

        private static string GetHtmlData(string html)
        {
            var sb = new StringBuilder(500);
            const string header =
@"Version:1.0
StartHTML:0000000001
EndHTML:0000000002
StartFragment:0000000003
EndFragment:0000000004";
            const string startFragmentText = "<!DOCTYPE HTML><!--StartFragment-->";
            const string endFragmentText = "<!--EndFragment-->";
            var startHtml = header.Length;
            var startFragment = startHtml + startFragmentText.Length;
            var endFragment = startFragment + html.Length;
            var endHtml = endFragment + endFragmentText.Length;
            sb.Append(header);
            sb.Replace("0000000001", $"{startHtml,8}");
            sb.Replace("0000000002", $"{endHtml,8}");
            sb.Replace("0000000003", $"{startFragment,8}");
            sb.Replace("0000000004", $"{endFragment,8}");
            sb.Append(startFragmentText);
            sb.Append(html);
            sb.Append(endFragmentText);
            return sb.ToString();
        }
    }
}
