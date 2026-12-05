#if UNITY_EDITOR
using System;
using System.IO;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace MotherHouse.CodexChat
{
    // Batch integration checks. Does not contact OpenAI or consume account limits.
    public static class CodexChatVerification
    {
        public static void RunBatch()
        {
            try
            {
                Verify();
                Debug.Log("CODEX_CHAT_CHECKS_PASSED");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void Assert(bool value, string message)
        { if (!value) throw new InvalidOperationException(message); }

        static void Verify()
        {
            var project = Directory.GetParent(Application.dataPath).FullName;
            var dir = Path.Combine(project, "Library", "CodexChat", "verification пробел");
            Directory.CreateDirectory(dir);
            string fake = Path.Combine(dir, "fake-codex");
            File.WriteAllText(fake, "#!/usr/bin/python3\n" +
                "import sys,json,pathlib,time,subprocess\n" +
                "args=sys.argv[1:]\n" +
                "prompt=sys.stdin.read()\n" +
                "if prompt == 'hang':\n" +
                " child=subprocess.Popen(['sleep','90'])\n" +
                " pathlib.Path(__file__).with_suffix('.pid').write_text(str(child.pid))\n" +
                " time.sleep(90)\n" +
                "if prompt == 'fail':\n" +
                " print(json.dumps({'type':'turn.failed','error':{'message':'test failure'}}),flush=True)\n" +
                " print('diagnostic',file=sys.stderr)\n" +
                " sys.exit(1)\n" +
                "expected='workspace-write' if prompt == 'edit' else 'read-only'\n" +
                "assert args[args.index('-s')+1] == expected\n" +
                "assert args[args.index('-m')+1] == 'model with spaces'\n" +
                "assert args[args.index('-C')+1] == str(pathlib.Path.cwd())\n" +
                "assert args[-1] == '-'\n" +
                "answer='Ответ: '+prompt\n" +
                "pathlib.Path(args[args.index('-o')+1]).write_text(answer)\n" +
                "print(json.dumps({'type':'item.completed','item':{'type':'agent_message','text':answer}}),flush=True)\n");
            using (var chmod = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/bin/chmod", "+x " + CodexChatRunner.Quote(fake)) { UseShellExecute = false }))
                chmod.WaitForExit();

            foreach (string prompt in new[] { "Привет \"мир\" $HOME `test`\nстрока 2", "edit", "fail" })
            {
                using (var runner = new CodexChatRunner())
                {
                    runner.Start(fake, project, "model with spaces", prompt == "edit", prompt);
                    Wait(runner);
                    if (prompt == "fail") Assert(runner.Error.Contains("test failure") && runner.Error.Contains("diagnostic"), "CLI error was lost.");
                    else Assert(string.IsNullOrEmpty(runner.Error) && runner.Result == "Ответ: " + prompt, "UTF-8, sandbox or argument round-trip failed: " + runner.Error);
                }
            }
            string pidFile = Path.ChangeExtension(fake, ".pid");
            if (File.Exists(pidFile)) File.Delete(pidFile);
            using (var runner = new CodexChatRunner())
            {
                runner.Start(fake, project, "", false, "hang");
                var deadline = DateTime.UtcNow.AddSeconds(10);
                while (!File.Exists(pidFile) && DateTime.UtcNow < deadline) Thread.Sleep(25);
                Assert(File.Exists(pidFile), "Cancellation fixture did not start.");
                int child = int.Parse(File.ReadAllText(pidFile));
                runner.Cancel();
                Assert(!runner.Running && runner.Error.Contains("остановлен"), "Cancellation did not complete.");
                Thread.Sleep(200);
                string proc = "/proc/" + child + "/stat";
                Assert(!File.Exists(proc) || File.ReadAllText(proc).Contains(") Z "), "Child process survived cancellation.");
            }
            var window = ScriptableObject.CreateInstance<CodexChatWindow>();
            var obj = new GameObject("Codex verification object");
            var previousSelection = Selection.objects;
            try
            {
                Selection.activeGameObject = obj;
                string context = window.CaptureContext();
                Assert(context.Contains(obj.name) && context.Contains("Transform"), "Selected object context missing.");
                string prompt = window.BuildPrompt("Проверка");
                Assert(prompt.Contains("Режим консультации") && prompt.EndsWith("Проверка"), "Prompt mode or question missing.");
                var original = new CodexChatWindow.History();
                original.messages.Add(new CodexChatWindow.Message { role = "user", text = "Привет\n\"Unity\"" });
                var restored = JsonUtility.FromJson<CodexChatWindow.History>(JsonUtility.ToJson(original));
                Assert(restored.messages[0].text == original.messages[0].text, "Conversation serialization failed.");
                Assert(File.Exists(CodexChatWindow.FindExecutable()), "Installed Codex CLI not detected.");
            }
            finally
            {
                Selection.objects = previousSelection;
                UnityEngine.Object.DestroyImmediate(obj);
                UnityEngine.Object.DestroyImmediate(window);
                Directory.Delete(dir, true);
            }
        }

        static void Wait(CodexChatRunner runner)
        {
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (runner.Running && DateTime.UtcNow < deadline) { Thread.Sleep(20); runner.Tick(); }
            Assert(!runner.Running, "CLI process did not finish.");
        }
    }
}
#endif
