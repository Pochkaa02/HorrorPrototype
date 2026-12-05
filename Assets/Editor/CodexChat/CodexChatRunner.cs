#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

namespace MotherHouse.CodexChat
{
    // No shell is involved. Prompts go through stdin, never through command arguments.
    internal sealed class CodexChatRunner : IDisposable
    {
        readonly ConcurrentQueue<string> lines = new ConcurrentQueue<string>();
        readonly StringBuilder diagnostics = new StringBuilder();
        Process process;
        string outputPath;
        bool grouped;
        volatile bool stdoutDone, stderrDone;
        DateTime started;
        public bool Running { get; private set; }
        public string Status { get; private set; }
        public string Result { get; private set; }
        public string Error { get; private set; }

        public static string Quote(string value)
        {
            // ProcessStartInfo uses command-line parsing even with UseShellExecute=false.
            var result = new StringBuilder("\"");
            int slashes = 0;
            foreach (char c in value)
            {
                if (c == '\\') { slashes++; continue; }
                if (c == '"') result.Append('\\', slashes * 2 + 1);
                else result.Append('\\', slashes);
                result.Append(c);
                slashes = 0;
            }
            return result.Append('\\', slashes * 2).Append('"').ToString();
        }

        public void Start(string executable, string project, string model, bool canEdit, string prompt)
        {
            if (Running) throw new InvalidOperationException("Запрос уже выполняется.");
            outputPath = Path.Combine(project, "Library", "CodexChat", "reply-" + Guid.NewGuid().ToString("N") + ".txt");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            string args = "--no-daemon -a never exec --ephemeral --skip-git-repo-check --color never --json -s "
                + (canEdit ? "workspace-write" : "read-only") + " -C " + Quote(project)
                + " -o " + Quote(outputPath);
            if (!string.IsNullOrWhiteSpace(model)) args += " -m " + Quote(model.Trim());
            args += " -";
            grouped = Application.platform == RuntimePlatform.LinuxEditor && File.Exists("/usr/bin/setsid");
            var info = new ProcessStartInfo
            {
                FileName = grouped ? "/usr/bin/setsid" : executable,
                Arguments = grouped ? Quote(executable) + " " + args : args,
                WorkingDirectory = project,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                StandardInputEncoding = new UTF8Encoding(false)
            };
            // Do not reuse the desktop task identity; the CLI performs its own login lookup.
            info.EnvironmentVariables.Remove("CODEX_THREAD_ID");
            info.EnvironmentVariables.Remove("CODEX_SESSION_ID");
            process = new Process { StartInfo = info };
            process.OutputDataReceived += (_, e) => { if (e.Data == null) stdoutDone = true; else lines.Enqueue(e.Data); };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data == null) stderrDone = true;
                else lock (diagnostics) { if (diagnostics.Length < 12000) diagnostics.AppendLine(e.Data); }
            };
            try
            {
                process.Start();
                Running = true;
                started = DateTime.UtcNow;
                Status = "Подключение к Codex…";
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.StandardInput.Write(prompt);
                process.StandardInput.Close();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Tick()
        {
            if (!Running) return;
            while (lines.TryDequeue(out string line))
            {
                try
                {
                    var ev = JsonUtility.FromJson<CliEvent>(line);
                    if (ev == null) continue;
                    if (ev.type == "turn.started") Status = "Codex работает…";
                    if (ev.item != null)
                    {
                        if (ev.item.type == "command_execution") Status = "Проверяет проект…";
                        if (ev.item.type == "file_change") Status = "Изменяет файлы проекта…";
                        if (ev.item.type == "agent_message" && ev.type == "item.completed")
                        { Result = ev.item.text; Status = "Получен ответ…"; }
                    }
                    if (ev.type == "error") Error = ev.message;
                    if (ev.type == "turn.failed") Error = ev.error != null ? ev.error.message : "Ошибка запроса Codex.";
                }
                catch (ArgumentException) { /* CLI notices are not always JSON. */ }
            }
            if ((DateTime.UtcNow - started).TotalMinutes > 10)
            { Cancel("Превышено время ожидания (10 минут). Попробуй запрос короче."); return; }
            if (!process.HasExited || !stdoutDone || !stderrDone) return;
            try
            {
                if (File.Exists(outputPath)) Result = File.ReadAllText(outputPath, Encoding.UTF8);
                if (process.ExitCode != 0 || !string.IsNullOrEmpty(Error))
                {
                    if (string.IsNullOrEmpty(Error)) Error = "Codex завершился с кодом " + process.ExitCode + ".";
                    lock (diagnostics) Error += "\n" + diagnostics;
                }
                else if (string.IsNullOrWhiteSpace(Result))
                    Error = "Codex не вернул текст. Проверь вход в аккаунт и доступные лимиты.";
            }
            catch (Exception e) { Error = "Не удалось прочитать ответ: " + e.Message; }
            finally { Running = false; Cleanup(); }
        }

        public void Cancel(string reason = "Запрос остановлен. Уже внесённые изменения файлов сохраняются.")
        {
            if (!Running) return;
            Error = reason;
            try
            {
                if (grouped)
                {
                    // The isolated Linux process group includes commands started by the agent.
                    using (var killer = Process.Start(new ProcessStartInfo("/bin/kill", "-KILL -- -" + process.Id)
                    { UseShellExecute = false, CreateNoWindow = true })) killer?.WaitForExit(1000);
                }
                if (!process.HasExited) process.Kill();
            }
            catch (InvalidOperationException) { }
            finally { Running = false; Cleanup(); }
        }

        void Cleanup()
        {
            process?.Dispose(); process = null;
            if (outputPath != null && File.Exists(outputPath))
                try { File.Delete(outputPath); } catch (IOException) { }
        }
        public void Dispose() { if (Running) Cancel(); else Cleanup(); }

        // Populated by Unity's JSON serializer, not by C# assignments.
#pragma warning disable 0649
        [Serializable] class CliEvent { public string type; public string message; public CliItem item; public CliError error; }
        [Serializable] class CliItem { public string type; public string text; }
        [Serializable] class CliError { public string message; }
#pragma warning restore 0649
    }
}
#endif
