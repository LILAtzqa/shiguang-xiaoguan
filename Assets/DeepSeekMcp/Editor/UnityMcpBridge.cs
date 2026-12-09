#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepSeek.UnityMcp
{
    /// <summary>
    /// A tiny localhost JSON bridge between the Unity Editor and the DeepSeek MCP server.
    /// The listener runs on a background thread; every command is dispatched on the main
    /// thread through EditorApplication.update, because Unity APIs are main-thread only.
    /// </summary>
    [InitializeOnLoad]
    public static class UnityMcpBridge
    {
        public const int DefaultPort = 17666;
        private const int MaxLogEntries = 500;
        private const string Prefix = "[DeepSeek MCP] ";

        private static readonly ConcurrentQueue<WorkItem> Work = new ConcurrentQueue<WorkItem>();
        private static readonly object LogLock = new object();
        private static readonly List<LogRecord> Logs = new List<LogRecord>();
        private static readonly object LifecycleLock = new object();

        private static TcpListener _listener;
        private static volatile bool _running;
        private static bool _pumpHooked;

        static UnityMcpBridge()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
            Application.logMessageReceivedThreaded += OnLog;
            Start(DefaultPort);
        }

        /// <summary>
        /// Runs after every script reload, including play-mode domain reloads, and
        /// restarts the listener if the process lost it. Start is idempotent.
        /// </summary>
        [DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            Start(DefaultPort);
        }

        [MenuItem("Tools/DeepSeek MCP/Restart Bridge")]
        public static void Restart()
        {
            Stop();
            Start(DefaultPort);
        }

        [MenuItem("Tools/DeepSeek MCP/Show Status")]
        public static void ShowStatus()
        {
            Debug.Log(Prefix + "running=" + _running + " port=" + DefaultPort + " project=" + ProjectPath);
        }

        public static void Start(int port)
        {
            lock (LifecycleLock)
            {
                if (_running) return;
                try
                {
                    var listener = new TcpListener(IPAddress.Loopback, port);
                    listener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                    listener.Start();
                    _listener = listener;
                    _running = true;

                    var thread = new Thread(AcceptLoop) { IsBackground = true, Name = "DeepSeek-Unity-MCP" };
                    thread.Start();

                    if (!_pumpHooked)
                    {
                        EditorApplication.update += Pump;
                        _pumpHooked = true;
                    }

                    Debug.Log(Prefix + "listening on 127.0.0.1:" + port);
                }
                catch (Exception exception)
                {
                    _running = false;
                    _listener = null;
                    Debug.LogError(Prefix + "could not start on port " + port + ": " + exception.Message);
                }
            }
        }

        public static void Stop()
        {
            lock (LifecycleLock)
            {
                _running = false;
                try
                {
                    if (_listener != null) _listener.Stop();
                }
                catch (Exception)
                {
                    // The socket is already gone; nothing to do.
                }
                _listener = null;

                if (_pumpHooked)
                {
                    EditorApplication.update -= Pump;
                    _pumpHooked = false;
                }
            }
        }

        private static void AcceptLoop()
        {
            while (_running)
            {
                TcpClient client;
                try
                {
                    client = _listener.AcceptTcpClient();
                }
                catch (Exception)
                {
                    break;
                }

                var connection = new ClientConnection(client);
                var thread = new Thread(connection.ReadLoop) { IsBackground = true, Name = "DeepSeek-Unity-MCP-Client" };
                thread.Start();
            }
        }

        private static void Pump()
        {
            if (!_running) return;

            WorkItem item;
            while (Work.TryDequeue(out item))
            {
                try
                {
                    item.Execute();
                }
                catch (Exception exception)
                {
                    item.ReplyError(exception.Message);
                }
            }
        }

        private static string ProjectPath
        {
            get { return Path.GetDirectoryName(Application.dataPath); }
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            lock (LogLock)
            {
                Logs.Add(new LogRecord
                {
                    type = type.ToString(),
                    message = condition,
                    stackTrace = stackTrace,
                    time = DateTime.Now.ToString("HH:mm:ss")
                });
                if (Logs.Count > MaxLogEntries)
                {
                    Logs.RemoveRange(0, Logs.Count - MaxLogEntries);
                }
            }
        }

        private static string Dispatch(string method, string args)
        {
            switch (method)
            {
                case "ping":
                    return JsonUtility.ToJson(Ping());
                case "status":
                    return JsonUtility.ToJson(Status());
                case "console":
                    return ConsoleCommand(JsonUtility.FromJson<ConsoleArgs>(args));
                case "menu":
                    return MenuCommand(JsonUtility.FromJson<MenuArgs>(args));
                case "playmode":
                    return PlayModeCommand(JsonUtility.FromJson<PlayModeArgs>(args));
                case "refresh":
                    AssetDatabase.Refresh();
                    return JsonUtility.ToJson(new RefreshResult { refreshed = true });
                case "create_object":
                    return CreateObjectCommand(JsonUtility.FromJson<CreateObjectArgs>(args));
                case "hierarchy":
                    return HierarchyCommand(JsonUtility.FromJson<HierarchyArgs>(args));
                case "scene":
                    return SceneCommand(JsonUtility.FromJson<SceneArgs>(args));
                default:
                    return null;
            }
        }

        private static PingResult Ping()
        {
            return new PingResult
            {
                pong = true,
                unityVersion = Application.unityVersion,
                projectPath = ProjectPath,
                isPlaying = EditorApplication.isPlaying,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
        }

        private static StatusResult Status()
        {
            var scene = EditorSceneManager.GetActiveScene();
            return new StatusResult
            {
                projectPath = ProjectPath,
                dataPath = Application.dataPath,
                productName = Application.productName,
                unityVersion = Application.unityVersion,
                platform = Application.platform.ToString(),
                isPlaying = EditorApplication.isPlaying,
                isPaused = EditorApplication.isPaused,
                isCompiling = EditorApplication.isCompiling,
                isUpdating = EditorApplication.isUpdating,
                isPlayingOrWillChangePlaymode = EditorApplication.isPlayingOrWillChangePlaymode,
                activeScene = scene.name,
                activeScenePath = scene.path,
                sceneDirty = scene.isDirty,
                selection = Selection.activeGameObject != null ? GetPath(Selection.activeGameObject) : null,
                selectionCount = Selection.gameObjects.Length,
                port = DefaultPort
            };
        }

        private static string ConsoleCommand(ConsoleArgs args)
        {
            if (args == null) args = new ConsoleArgs();
            int wanted = Mathf.Clamp(args.count <= 0 ? 30 : args.count, 1, MaxLogEntries);
            string level = string.IsNullOrEmpty(args.level) ? "all" : args.level.ToLowerInvariant();

            var result = new ConsoleResult { entries = new List<LogRecord>(), level = level, cleared = args.clear };
            lock (LogLock)
            {
                result.total = Logs.Count;
                if (args.clear)
                {
                    Logs.Clear();
                    return JsonUtility.ToJson(result);
                }

                for (int i = 0; i < Logs.Count; i++)
                {
                    if (!Matches(Logs[i].type, level)) continue;
                    result.entries.Add(Logs[i]);
                }
                if (result.entries.Count > wanted)
                {
                    result.entries.RemoveRange(0, result.entries.Count - wanted);
                }
            }
            return JsonUtility.ToJson(result);
        }

        private static bool Matches(string type, string level)
        {
            if (level == "all") return true;
            if (level == "error") return type == "Error" || type == "Exception" || type == "Assert";
            if (level == "warning") return type == "Warning";
            if (level == "log") return type == "Log";
            return true;
        }

        private static string MenuCommand(MenuArgs args)
        {
            if (args == null || string.IsNullOrEmpty(args.menuPath))
            {
                throw new Exception("menuPath is required, for example \"GameObject/3D Object/Cube\".");
            }

            bool executed = EditorApplication.ExecuteMenuItem(args.menuPath);
            if (!executed)
            {
                throw new Exception("Menu item not found or not executable: " + args.menuPath +
                                    ". Use the exact path shown in the Unity menu bar.");
            }

            return JsonUtility.ToJson(new MenuResult { menuPath = args.menuPath, executed = true });
        }

        private static string PlayModeCommand(PlayModeArgs args)
        {
            string action = args != null && !string.IsNullOrEmpty(args.action) ? args.action.ToLowerInvariant() : null;
            switch (action)
            {
                case "play":
                    EditorApplication.isPlaying = true;
                    break;
                case "stop":
                    EditorApplication.isPlaying = false;
                    break;
                case "pause":
                    EditorApplication.isPaused = true;
                    break;
                case "resume":
                    EditorApplication.isPaused = false;
                    break;
                case "toggle":
                    EditorApplication.isPlaying = !EditorApplication.isPlaying;
                    break;
                default:
                    throw new Exception("action must be one of: play, stop, pause, resume, toggle.");
            }

            return JsonUtility.ToJson(new PlayModeResult
            {
                action = action,
                isPlaying = EditorApplication.isPlaying,
                isPaused = EditorApplication.isPaused,
                isPlayingOrWillChangePlaymode = EditorApplication.isPlayingOrWillChangePlaymode
            });
        }

        private static string CreateObjectCommand(CreateObjectArgs args)
        {
            if (args == null) args = new CreateObjectArgs();
            string type = string.IsNullOrEmpty(args.type) ? "cube" : args.type.ToLowerInvariant();

            GameObject gameObject;
            switch (type)
            {
                case "cube":
                    gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    break;
                case "sphere":
                    gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    break;
                case "capsule":
                    gameObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    break;
                case "cylinder":
                    gameObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    break;
                case "plane":
                    gameObject = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    break;
                case "quad":
                    gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    break;
                case "empty":
                    gameObject = new GameObject();
                    break;
                default:
                    throw new Exception("Unsupported type \"" + type +
                                        "\". Use cube, sphere, capsule, cylinder, plane, quad or empty.");
            }

            gameObject.name = string.IsNullOrEmpty(args.name) ? type : args.name;
            gameObject.transform.position = new Vector3(args.x, args.y, args.z);

            if (!string.IsNullOrEmpty(args.parent))
            {
                var parent = FindByPath(args.parent);
                if (parent == null)
                {
                    UnityEngine.Object.DestroyImmediate(gameObject);
                    throw new Exception("Parent not found: " + args.parent);
                }
                gameObject.transform.SetParent(parent.transform, true);
            }

            Undo.RegisterCreatedObjectUndo(gameObject, "Create " + gameObject.name);
            Selection.activeGameObject = gameObject;
            EditorSceneManager.MarkSceneDirty(gameObject.scene);

            return JsonUtility.ToJson(new CreateObjectResult
            {
                name = gameObject.name,
                path = GetPath(gameObject),
                type = type,
                instanceId = gameObject.GetInstanceID()
            });
        }

        private static string HierarchyCommand(HierarchyArgs args)
        {
            if (args == null) args = new HierarchyArgs();
            int depth = Mathf.Clamp(args.depth <= 0 ? 2 : args.depth, 1, 10);
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var nodes = new List<HierarchyNode>();
            int rootCount = 0;

            foreach (var root in roots)
            {
                if (!args.includeInactive && !root.activeInHierarchy) continue;
                rootCount++;
                AddNode(root, depth, 0, null, args.includeInactive, nodes);
            }

            return JsonUtility.ToJson(new HierarchyResult
            {
                scene = scene.name,
                scenePath = scene.path,
                rootCount = rootCount,
                nodeCount = nodes.Count,
                nodes = nodes
            });
        }

        private static void AddNode(GameObject gameObject, int remainingDepth, int level, string parentPath,
            bool includeInactive, List<HierarchyNode> nodes)
        {
            string path = string.IsNullOrEmpty(parentPath) ? gameObject.name : parentPath + "/" + gameObject.name;
            nodes.Add(new HierarchyNode
            {
                name = gameObject.name,
                path = path,
                depth = level,
                active = gameObject.activeInHierarchy,
                childCount = gameObject.transform.childCount
            });

            if (remainingDepth <= 0) return;

            for (int i = 0; i < gameObject.transform.childCount; i++)
            {
                var child = gameObject.transform.GetChild(i).gameObject;
                if (!includeInactive && !child.activeInHierarchy) continue;
                AddNode(child, remainingDepth - 1, level + 1, path, includeInactive, nodes);
            }
        }

        private static string SceneCommand(SceneArgs args)
        {
            if (args == null) args = new SceneArgs();
            string action = string.IsNullOrEmpty(args.action) ? "current" : args.action.ToLowerInvariant();
            var active = EditorSceneManager.GetActiveScene();
            var scenes = new List<string>();

            switch (action)
            {
                case "current":
                    break;
                case "open":
                    if (string.IsNullOrEmpty(args.path)) throw new Exception("path is required for scene open.");
                    if (active.isDirty && !args.force)
                    {
                        throw new Exception("The active scene has unsaved changes. Save it first or pass force=true.");
                    }
                    EditorSceneManager.OpenScene(args.path, OpenSceneMode.Single);
                    break;
                case "save":
                    if (string.IsNullOrEmpty(active.path))
                    {
                        throw new Exception("The active scene has never been saved. Use File > Save As in the Editor first.");
                    }
                    EditorSceneManager.SaveScene(active);
                    break;
                case "new":
                    if (active.isDirty && !args.force)
                    {
                        throw new Exception("The active scene has unsaved changes. Save it first or pass force=true.");
                    }
                    EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                    break;
                case "list":
                    foreach (string guid in AssetDatabase.FindAssets("t:Scene"))
                    {
                        scenes.Add(AssetDatabase.GUIDToAssetPath(guid));
                    }
                    break;
                default:
                    throw new Exception("action must be one of: current, open, save, new, list.");
            }

            active = EditorSceneManager.GetActiveScene();
            return JsonUtility.ToJson(new SceneResult
            {
                action = action,
                name = active.name,
                path = active.path,
                isDirty = active.isDirty,
                scenes = scenes
            });
        }

        private static GameObject FindByPath(string path)
        {
            var direct = GameObject.Find(path);
            if (direct != null) return direct;

            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                var found = FindBelow(root.transform, path);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject FindBelow(Transform current, string path)
        {
            if (GetPath(current.gameObject) == path) return current.gameObject;
            for (int i = 0; i < current.childCount; i++)
            {
                var found = FindBelow(current.GetChild(i), path);
                if (found != null) return found;
            }
            return null;
        }

        private static string GetPath(GameObject gameObject)
        {
            var builder = new StringBuilder(gameObject.name);
            var current = gameObject.transform.parent;
            while (current != null)
            {
                builder.Insert(0, current.name + "/");
                current = current.parent;
            }
            return builder.ToString();
        }

        private sealed class ClientConnection
        {
            private readonly TcpClient _client;
            private readonly StreamWriter _writer;
            private readonly object _writeLock = new object();

            public ClientConnection(TcpClient client)
            {
                _client = client;
                var stream = client.GetStream();
                _writer = new StreamWriter(stream, new UTF8Encoding(false))
                {
                    AutoFlush = false,
                    NewLine = "\n"
                };
            }

            public void ReadLoop()
            {
                try
                {
                    var stream = _client.GetStream();
                    using (var reader = new StreamReader(stream, new UTF8Encoding(false)))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            if (line.Length == 0) continue;
                            Work.Enqueue(new WorkItem(this, line));
                        }
                    }
                }
                catch (Exception)
                {
                    // The editor or the client went away; the socket is closed below.
                }
                finally
                {
                    Close();
                }
            }

            public void Send(string json)
            {
                try
                {
                    lock (_writeLock)
                    {
                        _writer.WriteLine(json);
                        _writer.Flush();
                    }
                }
                catch (Exception)
                {
                    Close();
                }
            }

            public void Close()
            {
                try
                {
                    _client.Close();
                }
                catch (Exception)
                {
                    // Already closed.
                }
            }
        }

        private sealed class WorkItem
        {
            private readonly ClientConnection _connection;
            private readonly string _line;

            public WorkItem(ClientConnection connection, string line)
            {
                _connection = connection;
                _line = line;
            }

            public void Execute()
            {
                Request request;
                try
                {
                    request = JsonUtility.FromJson<Request>(_line);
                }
                catch (Exception exception)
                {
                    ReplyError("Malformed JSON: " + exception.Message);
                    return;
                }

                if (request == null || string.IsNullOrEmpty(request.method))
                {
                    ReplyError("Malformed request: expected {\"id\":\"1\",\"method\":\"ping\",\"args\":\"{}\"}.");
                    return;
                }

                string result;
                try
                {
                    result = Dispatch(request.method, string.IsNullOrEmpty(request.args) ? "{}" : request.args);
                }
                catch (Exception exception)
                {
                    ReplyError(exception.Message);
                    return;
                }

                if (result == null)
                {
                    ReplyError("Unknown method: " + request.method);
                    return;
                }

                _connection.Send(JsonUtility.ToJson(new Response
                {
                    id = request.id,
                    ok = true,
                    result = result,
                    error = null
                }));
            }

            public void ReplyError(string message)
            {
                string id = null;
                try
                {
                    var request = JsonUtility.FromJson<Request>(_line);
                    if (request != null) id = request.id;
                }
                catch (Exception)
                {
                    // Keep id null when the line is not parseable.
                }

                _connection.Send(JsonUtility.ToJson(new Response
                {
                    id = id,
                    ok = false,
                    result = null,
                    error = message
                }));
            }
        }

        [Serializable]
        private sealed class Request
        {
            public string id;
            public string method;
            public string args;
        }

        [Serializable]
        private sealed class Response
        {
            public string id;
            public bool ok;
            public string result;
            public string error;
        }

        [Serializable]
        private sealed class LogRecord
        {
            public string type;
            public string message;
            public string stackTrace;
            public string time;
        }

        [Serializable]
        private sealed class PingResult
        {
            public bool pong;
            public string unityVersion;
            public string projectPath;
            public bool isPlaying;
            public long timestamp;
        }

        [Serializable]
        private sealed class StatusResult
        {
            public string projectPath;
            public string dataPath;
            public string productName;
            public string unityVersion;
            public string platform;
            public bool isPlaying;
            public bool isPaused;
            public bool isCompiling;
            public bool isUpdating;
            public bool isPlayingOrWillChangePlaymode;
            public string activeScene;
            public string activeScenePath;
            public bool sceneDirty;
            public string selection;
            public int selectionCount;
            public int port;
        }

        [Serializable]
        private sealed class ConsoleArgs
        {
            public int count;
            public string level;
            public bool clear;
        }

        [Serializable]
        private sealed class ConsoleResult
        {
            public List<LogRecord> entries;
            public int total;
            public string level;
            public bool cleared;
        }

        [Serializable]
        private sealed class MenuArgs
        {
            public string menuPath;
        }

        [Serializable]
        private sealed class MenuResult
        {
            public string menuPath;
            public bool executed;
        }

        [Serializable]
        private sealed class PlayModeArgs
        {
            public string action;
        }

        [Serializable]
        private sealed class PlayModeResult
        {
            public string action;
            public bool isPlaying;
            public bool isPaused;
            public bool isPlayingOrWillChangePlaymode;
        }

        [Serializable]
        private sealed class RefreshResult
        {
            public bool refreshed;
        }

        [Serializable]
        private sealed class CreateObjectArgs
        {
            public string type;
            public string name;
            public float x;
            public float y;
            public float z;
            public string parent;
        }

        [Serializable]
        private sealed class CreateObjectResult
        {
            public string name;
            public string path;
            public string type;
            public int instanceId;
        }

        [Serializable]
        private sealed class HierarchyArgs
        {
            public int depth;
            public bool includeInactive;
        }

        [Serializable]
        private sealed class HierarchyNode
        {
            public string name;
            public string path;
            public int depth;
            public bool active;
            public int childCount;
        }

        [Serializable]
        private sealed class HierarchyResult
        {
            public string scene;
            public string scenePath;
            public int rootCount;
            public int nodeCount;
            public List<HierarchyNode> nodes;
        }

        [Serializable]
        private sealed class SceneArgs
        {
            public string action;
            public string path;
            public bool force;
        }

        [Serializable]
        private sealed class SceneResult
        {
            public string action;
            public string name;
            public string path;
            public bool isDirty;
            public List<string> scenes;
        }
    }
}
#endif
