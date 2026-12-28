using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.IO.Pipes;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;
internal class Kyze : ApplicationContext
{
	private static byte[] Resource(string name)
	{
		byte[] result;
		using (Stream manifestResourceStream = typeof(Kyze).Assembly.GetManifestResourceStream(name))
		{
			using (MemoryStream memoryStream = new MemoryStream())
			{
				manifestResourceStream.CopyTo(memoryStream);
				result = memoryStream.ToArray();
			}
		}
		return result;
	}
	private static JavaScriptSerializer Json()
	{
		return new JavaScriptSerializer
		{
			MaxJsonLength = 3000000
		};
	}
	[STAThread]
	private static int Main(string[] args)
	{
		int result;
		try
		{
			if (args.Contains("--test"))
			{
				Kyze.SelfTest();
				result = 0;
			}
			else
			{
				bool flag;
				using (new Mutex(true, "Local\\KyzeLauncher1", out flag))
				{
					if (!flag)
					{
						MessageBox.Show(Kyze.AlreadyRunning(), "KyzeLauncher");
						return 0;
					}
					Application.EnableVisualStyles();
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					Directory.CreateDirectory(Kyze.Store);
					using (Kyze kyze = new Kyze())
					{
						Application.Run(kyze);
					}
				}
				result = 0;
			}
		}
		catch (Exception ex)
		{
			MessageBox.Show(ex.Message, "KYZE 1.0");
			result = 1;
		}
		return result;
	}
	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr h, int mode);
	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr h);
	[DllImport("user32.dll")]
	private static extern bool IsWindow(IntPtr h);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetWindowText(IntPtr h, StringBuilder s, int len);
	[DllImport("user32.dll")]
	private static extern bool EnumWindows(Kyze.EnumProc cb, IntPtr p);
	private IntPtr FindWindow()
	{
		return this.window;
	}
	private Kyze()
	{
		this.ui.CreateControl();
		IntPtr handle = this.ui.Handle;
		this.LoadLocal();
		this.listener.Start(16);
		this.listenerPort = ((IPEndPoint)this.listener.LocalEndpoint).Port;
		this.origin = "http://127.0.0.1:" + this.listenerPort;
		ThreadPool.QueueUserWorkItem(delegate(object param0)
		{
			while (!this.quitting)
			{
				try
				{
					TcpClient client = this.listener.AcceptTcpClient();
					ThreadPool.QueueUserWorkItem(delegate(object param0)
					{
						this.Serve(client);
					});
				}
				catch
				{
					break;
				}
			}
		});
		this.tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		this.tray.Text = "KYZE 1.0";
		this.tray.DoubleClick += delegate(object param0, EventArgs param1)
		{
			this.Restore();
		};
		this.MenuLabels();
		this.tray.Visible = true;
		this.tick.Tick += delegate(object param0, EventArgs param1)
		{
			try
			{
				this.MonitorGame();
				if (this.connected && this.prefs.accepted)
				{
					this.PresenceTick();
					this.SocialTick();
				}
				if (this.connected && this.window == IntPtr.Zero && !this.hidden)
				{
					this.FindWindow();
				}
				if (this.window != IntPtr.Zero && !Kyze.IsWindow(this.window))
				{
					this.CloseView();
				}
				else if ((DateTime.UtcNow - this.lastPing).TotalSeconds > 20.0 && !this.hidden && this.FindWindow() == IntPtr.Zero && (this.connected || (DateTime.UtcNow - this.opened).TotalSeconds > 90.0))
				{
					this.CloseView();
				}
			}
			catch (Exception ex)
			{
				this.Note(ex.Message);
			}
		};
		this.tick.Start();
		this.Hardware();
		this.Open();
	}
	private static string AlreadyRunning()
	{
		string text = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
		try
		{
			if (File.Exists(Kyze.StateFile))
			{
				text = Kyze.Json().Deserialize<Kyze.Preferences>(File.ReadAllText(Kyze.StateFile)).lang;
			}
		}
		catch
		{
		}
		string a;
		if ((a = text) != null)
		{
			if (a == "pt")
			{
				return "O KyzeLauncher já está aberto. Clique duas vezes no ícone da bandeja do Windows.";
			}
			if (a == "es")
			{
				return "KyzeLauncher ya está abierto. Haz doble clic en su icono en la bandeja de Windows.";
			}
			if (a == "zh")
			{
				return "KyzeLauncher 已在运行。请双击 Windows 系统托盘中的图标。";
			}
			if (a == "ru")
			{
				return "KyzeLauncher уже запущен. Дважды щёлкните значок в области уведомлений Windows.";
			}
			if (a == "tr")
			{
				return "KyzeLauncher zaten açık. Windows sistem tepsisindeki simgeye çift tıklayın.";
			}
		}
		return "KyzeLauncher is already running. Double-click its icon in the Windows system tray.";
	}
	private string NativeText(params string[] text)
	{
		int num = Array.IndexOf<string>(new string[]
		{
			"pt",
			"en",
			"es",
			"zh",
			"ru",
			"tr"
		}, this.prefs.lang);
		return text[(num >= 0 && num < text.Length) ? num : 1];
	}
	private void MenuLabels()
	{
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
		int num = Array.IndexOf<string>(new string[]
		{
			"pt",
			"en",
			"es",
			"zh",
			"ru",
			"tr"
		}, this.prefs.lang);
		if (num < 0)
		{
			num = 0;
		}
		contextMenuStrip.Items.Add((new string[]
		{
			"Abrir KyzeLauncher",
			"Open KyzeLauncher",
			"Abrir KyzeLauncher",
			"打开 KyzeLauncher",
			"Открыть KyzeLauncher",
			"KyzeLauncher’ı aç"
		})[num], null, delegate(object param0, EventArgs param1)
		{
			this.Restore();
		});
		contextMenuStrip.Items.Add((new string[]
		{
			"Sair",
			"Exit",
			"Salir",
			"退出",
			"Выход",
			"Çıkış"
		})[num], null, delegate(object param0, EventArgs param1)
		{
			this.Quit();
		});
		ContextMenuStrip contextMenuStrip2 = this.tray.ContextMenuStrip;
		this.tray.ContextMenuStrip = contextMenuStrip;
		if (contextMenuStrip2 != null)
		{
			contextMenuStrip2.Dispose();
		}
	}
	private void HideView()
	{
		IntPtr intPtr = this.FindWindow();
		if (intPtr != IntPtr.Zero)
		{
			Kyze.ShowWindow(intPtr, 0);
			this.hidden = true;
		}
	}
	private void Restore()
	{
		this.hidden = false;
		IntPtr intPtr = this.FindWindow();
		if (intPtr == IntPtr.Zero)
		{
			if ((DateTime.UtcNow - this.opened).TotalSeconds > 2.0)
			{
				this.Open();
			}
			return;
		}
		Kyze.ShowWindow(intPtr, Kyze.IsIconic(intPtr) ? 9 : 5);
		this.FitShell();
		Kyze.SetForegroundWindow(intPtr);
	}
	private void CloseView()
	{
		if (this.fileWork)
		{
			return;
		}
		if (this.Busy)
		{
			this.hidden = true;
			this.window = IntPtr.Zero;
			return;
		}
		this.Quit();
	}
	private void Quit()
	{
		if (this.quitting)
		{
			return;
		}
		if (this.fileWork)
		{
			this.Restore();
			return;
		}
		if (this.Busy)
		{
			this.Restore();
			MessageBox.Show(this.NativeText(new string[]
			{
				"Feche o jogo antes de sair.",
				"Close the game first.",
				"Cierra el juego antes de salir.",
				"退出前请先关闭游戏。",
				"Сначала закройте игру.",
				"Önce oyunu kapatın."
			}), "KyzeLauncher");
			return;
		}
		this.quitting = true;
		this.tick.Stop();
		this.listener.Stop();
		this.tray.Visible = false;
		this.tray.Dispose();
		try
		{
			this.Save();
		}
		catch (Exception ex)
		{
			MessageBox.Show(ex.Message, "KyzeLauncher");
		}
		this.CloseSplash();
		if (this.shell != null)
		{
			this.shell.Dispose();
		}
		this.EndBranding();
		this.CloseRpc();
		if (this.shell != null && !this.shell.IsDisposed && !this.quitting)
		{
			this.shell.Show();
			if (this.shell.WindowState == FormWindowState.Minimized)
			{
				this.shell.WindowState = FormWindowState.Normal;
			}
			this.shell.Activate();
		}
		this.EndPresence();
		this.ui.Dispose();
		base.ExitThread();
	}
	private void Serve(TcpClient c)
	{
		try
		{
			c.ReceiveTimeout = 4000;
			c.SendTimeout = 4000;
			NetworkStream stream = c.GetStream();
			StringBuilder stringBuilder = new StringBuilder();
			int num = 0;
			while (stringBuilder.Length < 12288)
			{
				int num2 = stream.ReadByte();
				if (num2 < 0)
				{
					return;
				}
				stringBuilder.Append((char)num2);
				num = ((num2 == (int)"\r\n\r\n"[num]) ? (num + 1) : 0);
				if (num == 4)
				{
					break;
				}
			}
			if (num == 4)
			{
				string[] array = stringBuilder.ToString().Split(new string[]
				{
					"\r\n"
				}, StringSplitOptions.RemoveEmptyEntries);
				Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
				foreach (string text in array.Skip(1))
				{
					int num3 = text.IndexOf(':');
					if (num3 <= 0)
					{
						return;
					}
					dictionary.Add(text.Substring(0, num3), text.Substring(num3 + 1).Trim());
				}
				if (!("http://" + dictionary["Host"] != this.origin) && !dictionary.ContainsKey("Transfer-Encoding"))
				{
					string text2 = array[0].Split(new char[]
					{
						' '
					})[1];
					byte[] array2;
					string text3;
					if (array[0].StartsWith("GET "))
					{
						string key;
						switch (key = text2)
						{
						case "/":
							array2 = Kyze.Resource("index");
							text3 = "text/html";
							goto IL_3E1;
						case "/signature.js":
							array2 = Kyze.Resource("signature");
							text3 = "text/javascript";
							goto IL_3E1;
						case "/languages.js":
							array2 = Kyze.Resource("languages");
							text3 = "text/javascript";
							goto IL_3E1;
						case "/ui.js":
							array2 = Kyze.Resource("ui");
							text3 = "text/javascript";
							goto IL_3E1;
						case "/base.js":
							array2 = Kyze.Resource("base");
							text3 = "text/javascript";
							goto IL_3E1;
						case "/favicon.ico":
							array2 = Kyze.Resource("icon");
							text3 = "image/x-icon";
							goto IL_3E1;
						}
						return;
					}
					if (text2 != "/api" || !array[0].StartsWith("POST ") || dictionary["Origin"] != this.origin || dictionary["X-Kyze"] != Kyze.Key)
					{
						return;
					}
					int num5 = int.Parse(dictionary["Content-Length"]);
					if (num5 < 2 || num5 > 600000)
					{
						return;
					}
					byte[] array3 = new byte[num5];
					int num6;
					for (int i = 0; i < num5; i += num6)
					{
						num6 = stream.Read(array3, i, num5 - i);
						if (num6 < 1)
						{
							return;
						}
					}
					Kyze.Command req = Kyze.Json().Deserialize<Kyze.Command>(Encoding.UTF8.GetString(array3));
					object obj = this.ui.Invoke(new Func<object>(delegate()
					{
						object result;
						try
						{
							result = this.Dispatch(req);
						}
						catch (Exception ex2)
						{
							this.Note(ex2.Message);
							result = new
							{
								error = ex2.Message
							};
						}
						return result;
					}));
					Func<object> func = obj as Func<object>;
					if (func != null)
					{
						try
						{
							obj = func();
						}
						catch (Exception ex)
						{
							obj = new
							{
								error = ex.Message
							};
						}
					}
					array2 = Encoding.UTF8.GetBytes(Kyze.Json().Serialize(obj));
					text3 = "application/json";
					IL_3E1:
					byte[] bytes = Encoding.ASCII.GetBytes(string.Concat(new object[]
					{
						"HTTP/1.1 200 OK\r\nContent-Length: ",
						array2.Length,
						"\r\nContent-Type: ",
						text3,
						"; charset=utf-8\r\nCache-Control: no-store\r\nConnection: close\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nContent-Security-Policy: default-src 'none'; frame-ancestors 'none'; script-src 'self'; style-src 'unsafe-inline'; connect-src 'self'; img-src 'self' data:; base-uri 'none'; form-action 'none'\r\n\r\n"
					}));
					stream.Write(bytes, 0, bytes.Length);
					stream.Write(array2, 0, array2.Length);
				}
			}
		}
		catch
		{
		}
		finally
		{
			if (c != null)
			{
				((IDisposable)c).Dispose();
			}
		}
	}

	private static string StateFile
	{
		get
		{
			return Path.Combine(Kyze.Store, "config.json");
		}
	}
	private void Note(string msg)
	{
		this.notes.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "   " + msg);
		if (this.notes.Count > 120)
		{
			this.notes.RemoveAt(120);
		}
	}
	private static double Legacy(string[] a)
	{
		double num;
		if (a.Length <= 10 || !double.TryParse(a[10], NumberStyles.Float, CultureInfo.InvariantCulture, out num) || num < 0.0 || num >= 1000000000000.0)
		{
			throw new InvalidDataException("preferences.txt • invalid time");
		}
		return num;
	}
	private void LoadLocal()
	{
		if (File.Exists(Kyze.StateFile))
		{
			this.prefs = Kyze.Json().Deserialize<Kyze.Preferences>(File.ReadAllText(Kyze.StateFile));
			if (this.prefs == null || this.prefs.seconds < 0.0 || this.prefs.seconds >= 1000000000000.0)
			{
				throw new InvalidDataException(Kyze.StateFile);
			}
		}
		string path = Path.Combine(Kyze.Home, "preferences.txt");
		if (File.Exists(path))
		{
			try
			{
				string[] array = File.ReadAllLines(path);
				double val = Kyze.Legacy(array);
				if (!File.Exists(Kyze.StateFile))
				{
					this.prefs.root = array[0];
					this.prefs.game = array[1];
					this.prefs.name = array[3].Trim();
					this.prefs.intro = (array[5] == "1");
					this.prefs.showLogs = (array[9] == "1");
					this.prefs.minimize = ((array[8] == "Perguntar") ? "ask" : ((array[8] == "Minimizar") ? "yes" : "no"));
					if (array.Length > 13 && array[13] == "en")
					{
						this.prefs.lang = "en";
					}
				}
				this.prefs.seconds = Math.Max(val, this.prefs.seconds);
				this.prefs.imported = true;
			}
			catch (Exception ex)
			{
				this.warning = "preferences.txt • " + ex.Message;
			}
		}
		if (this.prefs.root == "" && File.Exists(Path.Combine(Application.StartupPath, "kyze.cmd")))
		{
			this.prefs.root = Application.StartupPath;
		}
		if (this.prefs.game == "")
		{
			this.prefs.game = Kyze.GameFolder(this.prefs.root);
		}
		this.Note("KYZE 1.0");
	}
	private static void Atomic(string dest, string content, string backup, bool bom)
	{
		string text = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			File.WriteAllText(text, content, new UTF8Encoding(bom));
			if (File.Exists(dest))
			{
				File.Replace(text, dest, backup);
			}
			else
			{
				File.Move(text, dest);
			}
		}
		finally
		{
			if (File.Exists(text))
			{
				File.Delete(text);
			}
		}
	}
	private void Save()
	{
		Kyze.Atomic(Kyze.StateFile, Kyze.Json().Serialize(this.prefs), Kyze.StateFile + ".bak", false);
	}
	private string Pick(string key)
	{
		string result;
		using (OpenFileDialog openFileDialog = new OpenFileDialog())
		{
			openFileDialog.Filter = ((key == "root") ? "KYZE|kyze.cmd" : "GTA VI|game_scarlett_master.exe");
			openFileDialog.CheckFileExists = true;
			openFileDialog.Multiselect = false;
			openFileDialog.RestoreDirectory = true;
			if (this.SelectDialog(openFileDialog) != DialogResult.OK)
			{
				result = "";
			}
			else
			{
				result = Path.GetDirectoryName(openFileDialog.FileName);
			}
		}
		return result;
	}
	private static string Local(string path)
	{
		string text = (path ?? "").Trim().Trim(new char[]
		{
			'"'
		});
		if (!Regex.IsMatch(text, "^[a-zA-Z]:\\\\") || text.IndexOfAny(new char[]
		{
			'\n',
			'\r',
			'"'
		}) >= 0)
		{
			throw new Exception("PATH");
		}
		return new DirectoryInfo(text).FullName;
	}
	private static string GameFolder(string root)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(root))
			{
				return "";
			}
			string path = Path.Combine(Kyze.Local(root), "game-dir.txt");
			if (File.Exists(path))
			{
				return File.ReadLines(path).FirstOrDefault<string>().Trim();
			}
		}
		catch
		{
		}
		return "";
	}
	private string Port(string file)
	{
		return Path.Combine(this.prefs.root, file);
	}
	private bool Has(string file)
	{
		return !string.IsNullOrWhiteSpace(this.prefs.root) && File.Exists(this.Port(file));
	}
	private bool GameOK()
	{
		return !string.IsNullOrWhiteSpace(this.prefs.game) && File.Exists(Path.Combine(this.prefs.game, "game_scarlett_master.exe"));
	}
	private bool Linked()
	{
		return this.GameOK() && string.Equals(Kyze.GameFolder(this.prefs.root).TrimEnd(new char[]
		{
			'\\'
		}), this.prefs.game.TrimEnd(new char[]
		{
			'\\'
		}), StringComparison.OrdinalIgnoreCase);
	}
	private bool Script()
	{
		return this.Has("kyze.cmd") && this.Has("bin\\launch-kyze.ps1") && (this.Has("engine\\kyze.exe") || this.Has("bin\\kyze.exe"));
	}
	private string Version()
	{
		try
		{
			if (this.Has("kyze.cmd"))
			{
				return Regex.Match(string.Join(" ", File.ReadLines(this.Port("kyze.cmd")).Take(4)), "v\\d+\\.\\d+\\.\\d+").Value;
			}
		}
		catch
		{
		}
		return "";
	}
	private void SetPaths(Kyze.Command r)
	{
		this.Idle();
		string text = Kyze.Local(r.value);
		if (!File.Exists(Path.Combine(text, "kyze.cmd")))
		{
			throw new Exception("kyze.cmd");
		}
		string text2 = Kyze.Local(r.game);
		if (!File.Exists(Path.Combine(text2, "game_scarlett_master.exe")))
		{
			throw new Exception("game_scarlett_master.exe");
		}
		if (string.Equals(text, text2, StringComparison.OrdinalIgnoreCase))
		{
			throw new Exception("PATH");
		}
		if (!string.Equals(Kyze.GameFolder(text), text2, StringComparison.OrdinalIgnoreCase))
		{
			if (!r.yes)
			{
				throw new Exception("game-dir.txt");
			}
			Kyze.Atomic(Path.Combine(text, "game-dir.txt"), text2 + "\r\n", Kyze.Backup(text, "game-dir.txt"), true);
		}
		this.Remember(this.prefs.root);
		this.Remember(text);
		if (!string.Equals(text, this.prefs.root, StringComparison.OrdinalIgnoreCase))
		{
			this.prefs.bindings = "";
		}
		this.prefs.root = text;
		this.prefs.game = text2;
		this.Save();
		this.Note("✓ game-dir.txt");
	}
	private void Change(Kyze.Command r)
	{
		string input = Kyze.Json().Serialize(this.prefs);
		try
		{
			string key;
			if ((key = r.key) != null)
			{
				switch (key)
				{
				case "collapsed":
					this.prefs.collapsed = r.yes;
					break;
				case "gpuId":
					this.prefs.gpuId = r.value;
					break;
				case "notify":
					this.prefs.notify = r.yes;
					break;
				case "confirm":
					this.prefs.confirm = r.yes;
					break;
				case "showLogs":
					this.prefs.showLogs = r.yes;
					break;
				case "discord":
					this.prefs.discord = r.yes;
					break;
				case "lang":
					if (!new string[] { "en", "ar" }.Contains(r.value))
					{
						throw new Exception("lang");
					}
					this.prefs.lang = r.value;
					break;
				case "participate":
					this.prefs.accepted = true;
					this.prefs.participate = r.yes;
					break;
				case "minimize":
					if (!new string[] { "ask", "yes", "no" }.Contains(r.value))
					{
						throw new Exception("minimize");
					}
					this.prefs.minimize = r.value;
					break;
				case "intro":
					this.prefs.intro = r.yes;
					break;
				case "profile":
					if (string.IsNullOrWhiteSpace(r.value) || r.value.Length > 36)
					{
						throw new Exception("Profile");
					}
					if (r.game != "" && (r.game.Length > 350000 || !Regex.IsMatch(r.game, "^data:image/(jpeg|png|webp);base64,[a-zA-Z0-9+/]+={0,2}$")))
					{
						throw new Exception("Image");
					}
					this.prefs.name = r.value.Trim();
					this.prefs.photo = r.game;
					break;
				default:
					goto IL_30F;
				}
				this.Save();
				goto IL_336;
			}
			IL_30F:
			throw new Exception("Setting");
		}
		catch
		{
			this.prefs = Kyze.Json().Deserialize<Kyze.Preferences>(input);
			throw;
		}
		IL_336:
		if (r.key == "lang")
		{
			this.MenuLabels();
		}
		if (r.key == "participate")
		{
			this.ResetPresence();
		}
	}
	private object Pulse()
	{
		object result;
		using (Process currentProcess = Process.GetCurrentProcess())
		{
			result = new
			{
				attached = (this.window != IntPtr.Zero && Kyze.IsWindow(this.window)),
				active = this.activeCount,
				seconds = this.prefs.seconds,
				sessionSeconds = (this.GameLive() && this.duration.IsRunning) ? (int)this.duration.Elapsed.TotalSeconds : 0,
				playing = this.GameLive(),
				busy = this.Busy,
				warning = this.warning,
				hw = this.hw,
				notice = this.lastResult,
				release = this.latest,
				rpc = this.rpcState,
				mem = currentProcess.WorkingSet64,
				portMem = this.PortMemory(),
				prep = this.PrepState()
			};
		}
		return result;
	}
	private object State()
	{
		return new
		{
			tools = this.PortTools(),
			installs = this.Installations(),
			gpuPref = this.GpuPreference(),
			folders = this.Folders(),
			prefs = this.prefs,
			pulse = this.Pulse(),
			game = this.GameOK(),
			script = this.Script(),
			linked = this.Linked(),
			version = (this.Has("kyze.cmd") ? Kyze.BuildAt(this.prefs.root) : ""),
			notes = this.notes.ToArray()
		};
	}
	private object Dispatch(Kyze.Command r)
	{
		this.lastPing = DateTime.UtcNow;
		this.connected = true;
		string action;
		if ((action = r.action) != null)
		{
			if (action == "state")
			{
				return this.State();
			}
			if (action == "pulse")
			{
				return this.Pulse();
			}
			if (action == "quit")
			{
				this.ui.BeginInvoke(new Action(this.Quit));
				return true;
			}
			if (action == "setting")
			{
				this.Change(r);
				return this.State();
			}
			if (action == "hide")
			{
				this.HideView();
				return true;
			}
		}
		if (!this.prefs.accepted)
		{
			throw new Exception("Setup");
		}
		string action2;
		switch (action2 = r.action)
		{
		case "pick":
		{
			string text = this.Pick(r.key);
			return new
			{
				path = text,
				game = ((r.key == "root") ? Kyze.GameFolder(text) : "")
			};
		}
		case "paths":
			this.SetPaths(r);
			return this.State();
		case "refresh":
			this.Hardware();
			return this.State();
		case "start":
			this.StartPort(r.yes);
			return this.State();
		case "stop":
			this.StopPort();
			return this.State();
		case "read":
			return this.Graphics();
		case "write":
			this.ApplyGraphics(r);
			return this.Graphics();
		case "capacity":
			return Kyze.Drives();
		case "storage":
			return Kyze.Disk(this.Has("kyze.cmd") ? this.prefs.root : "", r.yes);
		case "logs":
			return new
			{
				events = this.notes.ToArray(),
				text = this.Tail()
			};
		case "folder":
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>
			{
				{
					"app",
					Kyze.LauncherFolder()
				},
				{
					"config",
					Kyze.Store
				}
			};
			if (this.Has("kyze.cmd"))
			{
				dictionary["archive"] = this.ArchiveDir();
				dictionary["engine"] = this.Port("engine");
				dictionary["tools"] = (Directory.Exists(this.Port("bin\\tools")) ? this.Port("bin\\tools") : (Directory.Exists(this.Port("bin\\botoes")) ? this.Port("bin\\botoes") : this.prefs.root));
				dictionary["root"] = this.prefs.root;
				dictionary["mod"] = this.Port("mods");
				dictionary["save"] = this.Port("data");
				dictionary["cache"] = this.Port("cache");
				dictionary["logs"] = this.Port("logs");
			}
			if (!dictionary.ContainsKey(r.key) || !Directory.Exists(dictionary[r.key]))
			{
				throw new Exception("FOLDER");
			}
			return this.OpenDirectory(Kyze.Local(dictionary[r.key]));
		}
		}
		return this.Extra(r);
	}
	private void StopProbe()
	{
		if (this.startupProbe != null)
		{
			this.startupProbe.Stop();
			this.startupProbe.Dispose();
			this.startupProbe = null;
		}
	}
	private void ProbeForWindow()
	{
		this.StopProbe();
		this.startupProbe = new System.Windows.Forms.Timer
		{
			Interval = 120
		};
		this.startupProbe.Tick += delegate(object param0, EventArgs param1)
		{
			if (this.gameProc != null || !this.Busy || (DateTime.Now - this.launchTime).TotalSeconds > 15.0)
			{
				this.StopProbe();
				return;
			}
			try
			{
				this.MonitorGame();
			}
			catch
			{
				this.StopProbe();
			}
		};
		this.startupProbe.Start();
	}

	private bool Busy
	{
		get
		{
			return this.script != null || this.gameProc != null;
		}
	}
	private bool GameLive()
	{
		return this.gameProc != null && !this.gameProc.HasExited;
	}
	private long PortMemory()
	{
		long result;
		try
		{
			result = (this.GameLive() ? this.gameProc.WorkingSet64 : 0L);
		}
		catch
		{
			result = 0L;
		}
		return result;
	}
	private void Idle()
	{
		Process[] processesByName = Process.GetProcessesByName("kyze");
		foreach (Process process in processesByName)
		{
			process.Dispose();
		}
		if (this.Busy || this.fileWork || processesByName.Length > 0)
		{
			throw new Exception("BUSY");
		}
	}
	private void StartPort(bool hide)
	{
		this.Idle();
		if (!this.Script() || !this.Linked())
		{
			throw new Exception("PATH");
		}
		string workingDirectory = Kyze.Local(this.prefs.root);
		if (this.prefs.intro && File.ReadAllText(this.Port("bin\\launch-kyze.ps1")).IndexOf("$Intro", StringComparison.OrdinalIgnoreCase) < 0)
		{
			throw new Exception("INTRO");
		}
		this.launchTime = DateTime.Now;
		this.lastResult = "";
		ProcessStartInfo processStartInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c call kyze.cmd" + (this.prefs.intro ? " -Intro" : ""))
		{
			WorkingDirectory = workingDirectory,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardInput = true
		};
		string text = this.BindFile();
		if (!string.IsNullOrEmpty(this.prefs.bindings) && !File.Exists(text))
		{
			throw new IOException("BIND_MISSING");
		}
		if (File.Exists(text))
		{
			Kyze.NoLink(text);
			processStartInfo.EnvironmentVariables["LARP_MNK_BINDINGS"] = text;
			this.Note("LARP_MNK_BINDINGS • bindings.ini");
		}
		this.script = Process.Start(processStartInfo);
		this.script.StandardInput.Close();
		this.ProbeForWindow();
		this.Note("▶ kyze.cmd");
		if (hide)
		{
			this.HideView();
		}
		try
		{
			this.ShowSplash();
		}
		catch
		{
			this.CloseSplash();
		}
	}
	private void MonitorGame()
	{
		if (this.gameProc == null)
		{
			foreach (Process process in Process.GetProcessesByName("kyze"))
			{
				try
				{
					string procFile = process.MainModule.FileName;
					bool ours = string.Equals(procFile, this.Port("engine\\kyze.exe"), StringComparison.OrdinalIgnoreCase) ||
						string.Equals(procFile, this.Port("bin\\kyze.exe"), StringComparison.OrdinalIgnoreCase);
					if (ours && !process.HasExited)
					{
						bool launchedByUs = this.script != null;
						this.gameProc = process;
						this.StopProbe();
						this.BeginBranding();
						double already = Math.Max(0.0, (DateTime.Now - process.StartTime).TotalSeconds);
						this.initial = (this.lastSave = this.prefs.seconds);
						if (!launchedByUs)
						{
							this.launchTime = process.StartTime;
							this.initial = Math.Max(0.0, this.prefs.seconds - already);
							this.lastSave = this.prefs.seconds;
						}
						this.duration.Restart();
						this.Note("▶ kyze.exe");
						if (launchedByUs && this.shell != null && !this.shell.IsDisposed && this.shell.Visible)
						{
							this.shell.Hide();
						}
						break;
					}
				}
				catch
				{
				}
				process.Dispose();
			}
			if (this.gameProc == null && this.script != null && (this.script.HasExited || (DateTime.Now - this.launchTime).TotalMinutes > 2.0))
			{
				this.Finish("FAILED");
				return;
			}
		}
		if (this.gameProc == null)
		{
			return;
		}
		this.prefs.seconds = this.initial + this.duration.Elapsed.TotalSeconds;
		if (!this.GameLive())
		{
			this.Finish("ENDED");
			return;
		}
		this.gameProc.Refresh();
		try
		{
			this.FindGameCaption();
		}
		catch
		{
		}
		if (this.prefs.seconds - this.lastSave >= 15.0)
		{
			this.lastSave = this.prefs.seconds;
			try
			{
				this.Save();
			}
			catch (Exception ex)
			{
				this.warning = ex.Message;
			}
		}
	}
	private void StopPort()
	{
		if (!this.GameLive())
		{
			throw new Exception("BUSY");
		}
		string stopFile = this.gameProc.MainModule.FileName;
		if (!string.Equals(stopFile, this.Port("engine\\kyze.exe"), StringComparison.OrdinalIgnoreCase) &&
			!string.Equals(stopFile, this.Port("bin\\kyze.exe"), StringComparison.OrdinalIgnoreCase))
		{
			throw new Exception("PATH");
		}
		this.gameProc.Kill();
		this.Note("■ kyze.exe");
	}
	private void Finish(string result)
	{
		this.StopProbe();
		this.CloseSplash();
		this.duration.Stop();
		this.lastResult = result;
		this.Note(result + " • kyze.cmd");
		this.EndBranding();
		this.CloseRpc();
		if (this.shell != null && !this.shell.IsDisposed && !this.quitting)
		{
			this.shell.Show();
			if (this.shell.WindowState == FormWindowState.Minimized)
			{
				this.shell.WindowState = FormWindowState.Normal;
			}
			this.shell.Activate();
		}
		if (this.gameProc != null)
		{
			this.gameProc.Dispose();
		}
		this.gameProc = null;
		if (this.script != null)
		{
			this.script.Dispose();
		}
		this.script = null;
		try
		{
			this.Save();
		}
		catch (Exception ex)
		{
			this.warning = ex.Message;
		}
		this.Restore();
	}
	private string Tail()
	{
		if (!this.Has("logs\\play.log"))
		{
			return "";
		}
		string result;
		using (FileStream fileStream = new FileStream(this.Port("logs\\play.log"), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Write | FileShare.Delete))
		{
			fileStream.Position = Math.Max(0L, fileStream.Length - 48000L);
			using (StreamReader streamReader = new StreamReader(fileStream))
			{
				result = streamReader.ReadToEnd();
			}
		}
		return result;
	}
	private static int Contact(string method, string id)
	{
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://presence.zyron.site/v1/online");
		httpWebRequest.Method = method;
		httpWebRequest.Timeout = 5500;
		httpWebRequest.ReadWriteTimeout = 5500;
		httpWebRequest.AllowAutoRedirect = false;
		if (id != "")
		{
			httpWebRequest.Headers["X-Kyze-Session"] = id;
		}
		if (method == "POST")
		{
			httpWebRequest.ContentLength = 0L;
		}
		int result;
		using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
		{
			if (method == "DELETE")
			{
				result = -1;
			}
			else if (httpWebResponse.StatusCode != HttpStatusCode.OK)
			{
				result = -1;
			}
			else
			{
				using (StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream()))
				{
					Dictionary<string, object> dictionary = Kyze.Json().Deserialize<Dictionary<string, object>>(streamReader.ReadToEnd());
					result = ((dictionary["active"] is int) ? ((int)dictionary["active"]) : -1);
				}
			}
		}
		return result;
	}
	private void ResetPresence()
	{
		string old = this.session;
		this.session = "";
		Interlocked.Increment(ref this.epoch);
		this.nextPresence = DateTime.MinValue;
		this.activeCount = -1;
		if (old != "")
		{
			this.queue = this.queue.ContinueWith(delegate(Task previous)
			{
				try
				{
					Kyze.Contact("DELETE", old);
				}
				catch
				{
				}
			});
		}
	}
	private void PresenceTick()
	{
		bool flag = this.prefs.participate && this.GameLive();
		if (!flag && this.session != "")
		{
			this.ResetPresence();
		}
		if (flag && this.session == "")
		{
			if (!this.queue.IsCompleted)
			{
				return;
			}
			this.session = Guid.NewGuid().ToString("N");
			this.nextPresence = DateTime.MinValue;
		}
		if (DateTime.UtcNow < this.nextPresence || !this.queue.IsCompleted)
		{
			return;
		}
		string id = this.session;
		int turn = this.epoch;
		this.nextPresence = DateTime.UtcNow.AddMinutes(3.0);
		this.queue = this.queue.ContinueWith(delegate(Task previous)
		{
			if (turn != Volatile.Read(ref this.epoch))
			{
				return;
			}
			int num = -1;
			try
			{
				num = Kyze.Contact((id == "") ? "GET" : "POST", id);
			}
			catch
			{
			}
			if (turn == Volatile.Read(ref this.epoch))
			{
				this.activeCount = num;
			}
		});
	}
	private void EndPresence()
	{
		this.ResetPresence();
		this.queue.Wait(1800);
	}
	private static string Backup(string root, string name)
	{
		return Path.Combine(root, string.Concat(new string[]
		{
			name,
			".kyze-",
			DateTime.Now.ToString("yyyyMMdd-HHmmssfff"),
			"-",
			Guid.NewGuid().ToString("N").Substring(0, 6),
			".bak"
		}));
	}
	private static Dictionary<string, string> Parse(string s)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (object obj in Kyze.Entry.Matches(s))
		{
			Match match = (Match)obj;
			dictionary[match.Groups[2].Value.ToLowerInvariant()] = match.Groups[3].Value;
		}
		return dictionary;
	}
	private static string Edit(string s, Dictionary<string, string> changes, bool launch)
	{
		string text = s.Contains("\r\n") ? "\r\n" : "\n";
		Dictionary<string, string> left = new Dictionary<string, string>(changes);
		string text2 = Kyze.Entry.Replace(s, delegate(Match m)
		{
			string text6 = m.Groups[2].Value.ToLowerInvariant();
			if (!changes.ContainsKey(text6) || Kyze.LaunchKeys.Contains(text6) != launch)
			{
				return m.Value;
			}
			if (!left.Remove(text6))
			{
				throw new Exception("Duplicate • " + text6);
			}
			return m.Groups[1].Value + changes[text6] + m.Groups[4].Value;
		});
		foreach (KeyValuePair<string, string> keyValuePair in from v in left
		where Kyze.LaunchKeys.Contains(v.Key) == launch
		select v)
		{
			string text3 = keyValuePair.Key + " = " + keyValuePair.Value + text;
			if (launch)
			{
				text2 = text2 + text + text3;
			}
			else
			{
				string text4 = Kyze.Picture.Contains(keyValuePair.Key) ? "picture" : (Kyze.Other.Contains(keyValuePair.Key) ? "untested" : "");
				if (text4 == "")
				{
					if (!Kyze.RootKeys.Contains(keyValuePair.Key))
					{
						throw new Exception(keyValuePair.Key);
					}
					text2 = text3 + text2;
				}
				else
				{
					Match match = Regex.Match(text2, "(?im)^\\[" + text4 + "\\][ \\t]*\\r?\\n");
					if (!match.Success)
					{
						string text5 = text2;
						text2 = string.Concat(new string[]
						{
							text5,
							text,
							"[",
							text4,
							"]",
							text,
							text3
						});
					}
					else
					{
						text2 = text2.Insert(match.Index + match.Length, text3);
					}
				}
			}
		}
		return text2;
	}
	private static string Digest(string s)
	{
		string result;
		using (SHA256 sha = SHA256.Create())
		{
			result = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));
		}
		return result;
	}
	private static string Ini(string file, out bool bom)
	{
		bom = false;
		if (!File.Exists(file))
		{
			return "";
		}
		if (new FileInfo(file).Length > 262144L)
		{
			throw new InvalidDataException("INI");
		}
		byte[] array = File.ReadAllBytes(file);
		bom = (array.Length >= 3 && array[0] == 239 && array[1] == 187 && array[2] == 191);
		return new UTF8Encoding(false, true).GetString(array, bom ? 3 : 0, array.Length - (bom ? 3 : 0));
	}
	private object Graphics()
	{
		if (!this.Has("kyze.cmd") || !this.Has("data\\7952987A\\settings.ini"))
		{
			return new
			{
				missing = true
			};
		}
		bool flag;
		string text = Kyze.Ini(this.Port("data\\7952987A\\settings.ini"), out flag);
		string text2 = Kyze.Ini(this.Port("options.ini"), out flag);
		return new
		{
			values = Kyze.Parse(text),
			options = Kyze.Parse(text2),
			revision = Kyze.Digest(string.Concat(new string[]
			{
				this.prefs.root,
				"\0",
				text,
				"\0",
				text2
			}))
		};
	}
	private void ApplyGraphics(Kyze.Command req)
	{
		this.Idle();
		if (!req.yes || !this.Has("kyze.cmd") || !this.Has("data\\7952987A\\settings.ini") || req.changes == null || req.changes.Count == 0)
		{
			throw new Exception("INI");
		}
		string text = this.Port("data\\7952987A\\settings.ini");
		string text2 = this.Port("options.ini");
		bool bom;
		string text3 = Kyze.Ini(text, out bom);
		bool bom2;
		string text4 = Kyze.Ini(text2, out bom2);
		if (req.revision != Kyze.Digest(string.Concat(new string[]
		{
			this.prefs.root,
			"\0",
			text3,
			"\0",
			text4
		})))
		{
			throw new Exception("STALE");
		}
		foreach (KeyValuePair<string, string> keyValuePair in req.changes)
		{
			if (!Kyze.Picture.Contains(keyValuePair.Key) && !Kyze.Other.Contains(keyValuePair.Key) && !Kyze.RootKeys.Contains(keyValuePair.Key) && !Kyze.LaunchKeys.Contains(keyValuePair.Key))
			{
				throw new Exception("INI");
			}
			if (!Regex.IsMatch(keyValuePair.Key, "\\A[a-z0-9_]{1,60}\\z") || !Regex.IsMatch(keyValuePair.Value, "\\A[a-zA-Z0-9_. %/+-]{1,60}\\z"))
			{
				throw new Exception("INI");
			}
			if (keyValuePair.Key == "frame_rate" && !new string[]
			{
				"30",
				"40",
				"60"
			}.Contains(keyValuePair.Value))
			{
				throw new Exception("FPS");
			}
			if (keyValuePair.Key == "stream_budget" && keyValuePair.Value != "default" && !Regex.IsMatch(keyValuePair.Value, "^\\d{1,5}$"))
			{
				throw new Exception("MB");
			}
		}
		string text5 = Kyze.Edit(text3, req.changes, false);
		string text6 = Kyze.Edit(text4, req.changes, true);
		string text7 = Kyze.Backup(Path.GetDirectoryName(text), "settings.ini");
		string backup = Kyze.Backup(this.prefs.root, "options.ini");
		if (text5 != text3)
		{
			Kyze.Atomic(text, text5, text7, bom);
		}
		try
		{
			if (text6 != text4)
			{
				Kyze.Atomic(text2, text6, backup, bom2);
			}
		}
		catch
		{
			if (text5 != text3)
			{
				File.Replace(text7, text, null);
			}
			throw;
		}
		this.Note("✓ " + string.Join(", ", req.changes.Keys));
	}
	private static void TestPreset1650()
	{
		Dictionary<string, string> dictionary = Kyze.Parse(Encoding.UTF8.GetString(Kyze.Resource("preset1650")).TrimStart(new char[]
		{
			'﻿'
		}));
		if (dictionary.Count != 101 || dictionary["resolution"] != "1280x720" || dictionary["upscaler"] != "xess" || dictionary["frame_generator"] != "xess" || dictionary["desired_fps"] != "30")
		{
			throw new Exception("GTX 1650");
		}
		foreach (string text in dictionary.Keys)
		{
			if (!Kyze.RootKeys.Contains(text) && !Kyze.Picture.Contains(text) && !Kyze.Other.Contains(text))
			{
				throw new Exception("GTX 1650 • " + text);
			}
		}
		string text2 = Kyze.Edit("resolution = default\r\n[picture]\r\n[untested]\r\n", dictionary, false);
		Dictionary<string, string> roundTrip = Kyze.Parse(text2);
		if (dictionary.Any((KeyValuePair<string, string> kv) => !roundTrip.ContainsKey(kv.Key) || roundTrip[kv.Key] != kv.Value) || text2.IndexOf("desired_fps = 30", StringComparison.Ordinal) < text2.IndexOf("[untested]", StringComparison.Ordinal) || Kyze.Edit("frame_rate = 60\r\n", dictionary, true) != "frame_rate = 60\r\n")
		{
			throw new Exception("GTX 1650 INI");
		}
	}
	private static void SelfTest()
	{
		if (Kyze.CpuName("AMD Ryzen 7 5800X 8-Core Processor") != "AMD Ryzen 7 5800X" || Kyze.ShortGpu("NVIDIA GeForce GTX 1660 Ti") != "NVIDIA GTX 1660 Ti")
		{
			throw new Exception("Hardware");
		}
		Kyze.TestTransferLayout();
		Kyze.TestBindings();
		Kyze.TestMonitorArea();
		Kyze.TestMods();
		if (Kyze.GameCaption("KYZE-LAUNCHER") != "KyzeLauncher" || Kyze.GameCaption("kyze-launcher | larp 19 fps") != "KyzeLauncher" || Kyze.GameCaption("KYZE-LAUNCHER settings") != null)
		{
			throw new Exception("KYZE-LAUNCHER");
		}
		using (MemoryStream memoryStream = new MemoryStream(Kyze.Resource("icon")))
		{
			using (Icon icon = new Icon(memoryStream, 16, 16))
			{
				if (icon.Handle == IntPtr.Zero)
				{
					throw new Exception("Icon");
				}
			}
		}
		if (Kyze.GameCaption("Kyze | larp 60 fps") != "KyzeLauncher" || Kyze.GameCaption("Kyze Launcher") != "KyzeLauncher" || Kyze.GameCaption("KyzeLauncher") != "KyzeLauncher" || Kyze.GameCaption("Other") != null)
		{
			throw new Exception("Caption");
		}
		if (Kyze.GameCaption("Kyze | larp 19 fps 52.5 ms/frame 6642 draws/frame") != "KyzeLauncher" || Kyze.GameCaption("KyzeLauncher | larp 60 fps") != "KyzeLauncher")
		{
			throw new Exception("Caption");
		}
		Kyze.TestPreset1650();
		if (Kyze.Resource("languages").Length < 500)
		{
			throw new Exception("languages");
		}
		if (Kyze.Resource("signature").Length < 500 || Kyze.Resource("index").Length < 500 || Kyze.Resource("ui").Length < 500 || Kyze.Resource("base").Length < 500)
		{
			throw new Exception("UI");
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		Kyze.DescribeCards(dictionary, new List<Kyze.Card>
		{
			new Kyze.Card
			{
				name = "Intel UHD Graphics",
				driver = "10.2",
				id = "igpu",
				bytes = 134217728L,
				rank = 1
			},
			new Kyze.Card
			{
				name = "NVIDIA GeForce GTX 1660 Ti",
				driver = "32.0.15.7041",
				id = "dgpu",
				bytes = 6227702579L,
				rank = 0
			}
		});
		if (dictionary["device0"] != "NVIDIA GTX 1660 Ti · 6 GB" || dictionary["driver0"] != "570.41" || dictionary["id1"] != "igpu" || dictionary["device1"] != "Intel UHD Graphics · 128 MB")
		{
			throw new Exception("GPU");
		}
		string[] a = new string[]
		{
			"",
			"",
			"",
			"A",
			"",
			"0",
			"0",
			"1",
			"",
			"0",
			"12345.5"
		};
		if (Kyze.Legacy(a) != 12345.5)
		{
			throw new Exception("Legacy");
		}
		Dictionary<string, string> changes = new Dictionary<string, string>
		{
			{
				"frame_rate",
				"60"
			},
			{
				"resolution",
				"1664x936"
			},
			{
				"draw_scale",
				"20%"
			}
		};
		string text = Kyze.Edit("resolution = default  ; ok\r\n[picture]\r\nreflex = off\r\n", changes, false);
		string text2 = Kyze.Edit("frame_rate = 30\ndyn_lod = 15,19,0.6,0.8\n", changes, true);
		if (!text.Contains("1664x936  ; ok") || Kyze.Parse(text)["draw_scale"] != "20%" || Kyze.Parse(text2)["frame_rate"] != "60" || !text2.Contains("dyn_lod = 15,19,0.6,0.8") || text2.Contains("resolution"))
		{
			throw new Exception("INI test");
		}
		if (Kyze.Json().Deserialize<Kyze.Preferences>(Kyze.Json().Serialize(new Kyze.Preferences())).participate)
		{
			throw new Exception("Consent");
		}
		Kyze.Command command = Kyze.Json().Deserialize<Kyze.Command>("{\"action\":\"write\",\"yes\":true,\"changes\":{\"frame_rate\":\"60\"}}");
		if (command.action != "write" || !command.yes || command.changes["frame_rate"] != "60")
		{
			throw new Exception("Command");
		}
		string text3 = Path.Combine(Path.GetTempPath(), "Kyze-Test-" + Guid.NewGuid().ToString("N") + ".ini");
		try
		{
			Kyze.Atomic(text3, "frame_rate = 30\r\nvoxel_grid = auto\r\n", null, true);
			bool flag;
			string text4 = Kyze.Ini(text3, out flag);
			Kyze.Atomic(text3, Kyze.Edit(text4, command.changes, true), text3 + ".bak", flag);
			if (!flag || Kyze.Ini(text3 + ".bak", out flag) != text4 || !Kyze.Ini(text3, out flag).Contains("voxel_grid = auto") || !flag)
			{
				throw new Exception("Backup");
			}
		}
		finally
		{
			if (File.Exists(text3))
			{
				File.Delete(text3);
			}
			if (File.Exists(text3 + ".bak"))
			{
				File.Delete(text3 + ".bak");
			}
		}
	}
	private static void Query(string table, Action<ManagementObject> visit)
	{
		try
		{
			using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT * FROM " + table))
			{
				using (ManagementObjectCollection managementObjectCollection = managementObjectSearcher.Get())
				{
					foreach (ManagementBaseObject managementBaseObject in managementObjectCollection)
					{
						ManagementObject managementObject = (ManagementObject)managementBaseObject;
						using (managementObject)
						{
							try
							{
								visit(managementObject);
							}
							catch
							{
							}
						}
					}
				}
			}
		}
		catch
		{
		}
	}
	private static string Memory(long bytes)
	{
		if (bytes <= 0L)
		{
			return "";
		}
		return Math.Round((double)bytes / 1073741824.0, 1) + " GB";
	}
	private static long VideoRam(string pnp)
	{
		long result;
		try
		{
			if (pnp == "")
			{
				result = 0L;
			}
			else
			{
				string text = Registry.GetValue("HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Enum\\" + pnp, "Driver", null) as string;
				if (string.IsNullOrEmpty(text))
				{
					result = 0L;
				}
				else
				{
					object value = Registry.GetValue("HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\Class\\" + text, "HardwareInformation.qwMemorySize", null);
					if (value is byte[])
					{
						result = BitConverter.ToInt64((byte[])value, 0);
					}
					else
					{
						result = Convert.ToInt64(value);
					}
				}
			}
		}
		catch
		{
			result = 0L;
		}
		return result;
	}
	private void Hardware()
	{
		if (this.reading)
		{
			return;
		}
		this.reading = true;
		Task.Run(delegate()
		{
			try
			{
				Dictionary<string, string> h = new Dictionary<string, string>();
				Kyze.Query("Win32_Processor", delegate(ManagementObject x)
				{
					h["cpu"] = Kyze.CpuName(string.Concat(x["Name"]));
				});
				long ram = 0L;
				long page = 0L;
				HashSet<string> types = new HashSet<string>();
				Dictionary<int, string> labels = new Dictionary<int, string>
				{
					{
						18,
						"DDR"
					},
					{
						19,
						"DDR2"
					},
					{
						24,
						"DDR3"
					},
					{
						26,
						"DDR4"
					},
					{
						27,
						"LPDDR"
					},
					{
						28,
						"LPDDR2"
					},
					{
						29,
						"LPDDR3"
					},
					{
						30,
						"LPDDR4"
					},
					{
						34,
						"DDR5"
					},
					{
						35,
						"LPDDR5"
					}
				};
				Kyze.Query("Win32_PhysicalMemory", delegate(ManagementObject x)
				{
					ram += Convert.ToInt64(x["Capacity"]);
					int key = Convert.ToInt32(x["SMBIOSMemoryType"]);
					if (!labels.ContainsKey(key))
					{
						key = Convert.ToInt32(x["MemoryType"]);
					}
					if (labels.ContainsKey(key))
					{
						types.Add(labels[key]);
					}
				});
				if (ram > 0L)
				{
					h["ram"] = Kyze.Memory(ram) + ((types.Count > 0) ? (" · " + string.Join(" / ", types)) : "");
				}
				Kyze.Query("Win32_PageFileUsage", delegate(ManagementObject x)
				{
					page += Convert.ToInt64(x["AllocatedBaseSize"]) * 1048576L;
				});
				if (page > 0L)
				{
					h["page"] = Kyze.Memory(page);
				}
				Kyze.Query("Win32_OperatingSystem", delegate(ManagementObject x)
				{
					h["os"] = x["Caption"] + " · " + x["BuildNumber"];
				});
				Kyze.Cards(h);
				Kyze.Query("Win32_ComputerSystem", delegate(ManagementObject x)
				{
					h["autoPage"] = string.Concat(x["AutomaticManagedPagefile"]);
				});
				this.hw = h;
			}
			finally
			{
				this.reading = false;
			}
		});
	}
	private static long Size(string dir, string skip)
	{
		long num = 0L;
		try
		{
			if (string.Equals(dir, skip, StringComparison.OrdinalIgnoreCase) || (File.GetAttributes(dir) & FileAttributes.ReparsePoint) != (FileAttributes)0)
			{
				return 0L;
			}
			foreach (string fileName in Directory.EnumerateFiles(dir))
			{
				num += new FileInfo(fileName).Length;
			}
			foreach (string dir2 in Directory.EnumerateDirectories(dir))
			{
				long num2 = Kyze.Size(dir2, skip);
				if (num2 < 0L)
				{
					return -1L;
				}
				num += num2;
			}
		}
		catch
		{
			return -1L;
		}
		return num;
	}
	private static object Drives()
	{
		var drives = (from d in DriveInfo.GetDrives()
		where d.DriveType == DriveType.Fixed && d.IsReady
		select new
		{
			drive = d.Name,
			total = d.TotalSize,
			free = d.TotalFreeSpace
		}).ToArray();
		return new
		{
			drives
		};
	}
	private static Func<object> Disk(string path, bool force)
	{
		string app = Kyze.LauncherFolder().TrimEnd(new char[]
		{
			'\\'
		});
		string root = path.TrimEnd(new char[]
		{
			'\\'
		});
		if (root.Length <= 3)
		{
			root = "";
		}
		return delegate()
		{
			object result;
			lock (Kyze.diskLock)
			{
				if (!force && Kyze.diskKey == root && DateTime.UtcNow < Kyze.diskExpires)
				{
					result = Kyze.diskSnapshot;
				}
				else
				{
					Dictionary<string, long> dictionary = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
					foreach (string key in new string[]
					{
						"engine",
						"cache",
						"data",
						"mods",
						"logs"
					})
					{
						dictionary[key] = 0L;
					}
					long num = 0L;
					if (root != "")
					{
						try
						{
							Kyze.NoLink(root);
							foreach (string fileName in Directory.EnumerateFiles(root))
							{
								num += new FileInfo(fileName).Length;
							}
							foreach (string text in Directory.EnumerateDirectories(root))
							{
								long num2 = Kyze.Size(text, app);
								string fileName2 = Path.GetFileName(text);
								if (dictionary.ContainsKey(fileName2))
								{
									dictionary[fileName2] = num2;
								}
								if (num2 < 0L)
								{
									num = -1L;
								}
								else if (num >= 0L)
								{
									num += num2;
								}
							}
						}
						catch
						{
							num = -1L;
						}
					}
					Kyze.diskSnapshot = new
					{
						sizes = dictionary,
						app = app,
						port = root,
						appSize = ((app.Length <= 3) ? -1L : Kyze.Size(app, root)),
						portSize = num
					};
					Kyze.diskKey = root;
					Kyze.diskExpires = DateTime.UtcNow.AddMinutes(2.0);
					result = Kyze.diskSnapshot;
				}
			}
			return result;
		};
	}
	[DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
	[DllImport("dxgi.dll", ExactSpelling = true)]
	private static extern int CreateDXGIFactory1(ref Guid iid, out IntPtr factory);
	private static Delegate Slot(IntPtr ptr, int index, Type kind)
	{
		return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(ptr), index * IntPtr.Size), kind);
	}
	private static List<Kyze.AdapterDesc> HighPerformance()
	{
		List<Kyze.AdapterDesc> list = new List<Kyze.AdapterDesc>();
		IntPtr zero = IntPtr.Zero;
		try
		{
			Guid guid = new Guid("c1b6694f-ff09-44a9-b03c-77900a0a1d17");
			Guid guid2 = new Guid("29038f61-3839-4626-91fd-086879011a05");
			if (Kyze.CreateDXGIFactory1(ref guid, out zero) < 0)
			{
				return list;
			}
			Kyze.EnumByPreference enumByPreference = (Kyze.EnumByPreference)Kyze.Slot(zero, 29, typeof(Kyze.EnumByPreference));
			uint num = 0U;
			IntPtr intPtr;
			while (num < 32U && enumByPreference(zero, num, 2U, ref guid2, out intPtr) >= 0)
			{
				try
				{
					Kyze.GetDesc1 getDesc = (Kyze.GetDesc1)Kyze.Slot(intPtr, 10, typeof(Kyze.GetDesc1));
					Kyze.AdapterDesc item;
					if (getDesc(intPtr, out item) >= 0 && (item.flags & 3U) == 0U && item.vendor != 5140U)
					{
						list.Add(item);
					}
				}
				finally
				{
					Marshal.Release(intPtr);
				}
				num += 1U;
			}
		}
		catch
		{
			list.Clear();
		}
		finally
		{
			if (zero != IntPtr.Zero)
			{
				Marshal.Release(zero);
			}
		}
		return list;
	}
	private static string CpuName(string name)
	{
		string input = Regex.Replace(name, "(?i)\\((?:R|TM)\\)|\\b(?:\\d+[\\s-]+Core\\s+)?Processor\\b|\\s+with\\s+Radeon.*$|\\s+(?:CPU\\s*)?@\\s*[\\d.,]+\\s*GHz.*$", " ");
		return Regex.Replace(input, "\\s+", " ").Trim();
	}
	private static string ShortGpu(string name)
	{
		return Regex.Replace(name, "(?i)\\bNVIDIA\\s+GeForce\\s+(?=(?:GTX|RTX)\\b)", "NVIDIA ").Trim();
	}
	private static void Cards(Dictionary<string, string> h)
	{
		List<Kyze.Card> cards = new List<Kyze.Card>();
		Kyze.Query("Win32_VideoController", delegate(ManagementObject x)
		{
			string text = string.Concat(x["PNPDeviceID"]);
			if (!text.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			cards.Add(new Kyze.Card
			{
				name = string.Concat(x["Name"]),
				driver = string.Concat(x["DriverVersion"]),
				pnp = text,
				id = Kyze.Digest(text),
				bytes = Kyze.VideoRam(text)
			});
		});
		int num = 0;
		foreach (Kyze.AdapterDesc d in Kyze.HighPerformance())
		{
			string prefix = string.Format("PCI\\VEN_{0:X4}&DEV_{1:X4}&SUBSYS_{2:X8}", d.vendor, d.device, d.subsystem);
			Kyze.Card card = cards.FirstOrDefault((Kyze.Card x) => x.rank == 1000 && x.pnp.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
				?? cards.FirstOrDefault((Kyze.Card x) => x.rank == 1000 && string.Equals(x.name, d.name, StringComparison.OrdinalIgnoreCase));
			if (card == null)
			{
				card = new Kyze.Card
				{
					name = d.name,
					driver = "",
					id = Kyze.Digest(prefix + "-" + num)
				};
				cards.Add(card);
			}
			UIntPtr dedicatedVideo = d.dedicatedVideo;
			card.bytes = (long)dedicatedVideo.ToUInt64();
			card.rank = num++;
		}
		Kyze.DescribeCards(h, cards);
		try
		{
			object value = Registry.GetValue("HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", "HwSchMode", null);
			if (value != null)
			{
				h["hags"] = value.ToString();
			}
		}
		catch
		{
		}
	}
	private static void DescribeCards(Dictionary<string, string> h, List<Kyze.Card> cards)
	{
		int num = 0;
		foreach (Kyze.Card card in from x in cards
		orderby x.rank, Regex.IsMatch(x.name, "(?i)\\b(GTX|RTX|RX|Quadro|Arc\\s+[AB]\\d+)") descending, x.bytes descending
		select x)
		{
			string text = card.driver;
			string text2 = text.Replace(".", "");
			if (card.name.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 && Regex.IsMatch(text2, "^\\d{6,}$"))
			{
				text = text2.Substring(text2.Length - 5).Insert(3, ".");
			}
			string text3 = (card.bytes >= 1073741824L) ? (Math.Round((double)card.bytes / 1073741824.0, 0, MidpointRounding.AwayFromZero) + " GB") : ((card.bytes >= 1048576L) ? (card.bytes / 1048576L + " MB") : "");
			h["id" + num] = card.id;
			h["driver" + num] = text;
			h["name" + num] = card.name;
			h["device" + num] = Kyze.ShortGpu(card.name) + ((text3 != "") ? (" · " + text3) : "");
			num++;
		}
		h["count"] = num.ToString();
	}
	private string GpuPreference()
	{
		if (!this.Has("bin\\kyze.exe"))
		{
			return "";
		}
		string result;
		try
		{
			result = string.Concat(Registry.GetValue("HKEY_CURRENT_USER\\Software\\Microsoft\\DirectX\\UserGpuPreferences", this.Port("bin\\kyze.exe"), null));
		}
		catch
		{
			result = "";
		}
		return result;
	}
	private void Remember(string root)
	{
		if (string.IsNullOrWhiteSpace(root))
		{
			return;
		}
		this.prefs.roots = (this.prefs.roots ?? new string[0]).Concat(new string[]
		{
			root
		}).Distinct(StringComparer.OrdinalIgnoreCase).ToArray<string>();
	}
	private static string BuildAt(string dir)
	{
		string result;
		try
		{
			string path = Path.Combine(dir, "BUILD.txt");
			if (!File.Exists(path))
			{
				path = Path.Combine(dir, "kyze.cmd");
			}
			result = Regex.Match(string.Join(" ", File.ReadLines(path).Take(4)), "v\\d+\\.\\d+\\.\\d+(?:-[\\w.-]+)?").Value;
		}
		catch
		{
			result = "";
		}
		return result;
	}
	private object Installations()
	{
		this.Remember(this.prefs.root);
		return (from x in this.prefs.roots
		select new
		{
			root = x,
			version = Kyze.BuildAt(x),
			available = File.Exists(Path.Combine(x, "kyze.cmd")),
			game = Kyze.GameFolder(x)
		}).ToArray();
	}
	private object Folders()
	{
		if (!this.Has("kyze.cmd"))
		{
			return new
			{

			};
		}
		return new
		{
			mods = Directory.Exists(this.Port("mods")),
			xess = this.Has("engine\\xess\\libxess.dll"),
			fsr = Directory.Exists(this.Port("engine\\fsr")),
			dlss = Directory.Exists(this.Port("engine\\dlss")),
			settings = this.Has("data\\7952987A\\settings.ini"),
			options = this.Has("options.ini"),
			recommended = this.Has("launcher\\settings-recomendado.ini"),
			logs = this.Has("logs\\play.log")
		};
	}
	private string BindFile()
	{
		if (!string.IsNullOrEmpty(this.prefs.bindings))
		{
			string text = Kyze.Local(this.prefs.bindings);
			if (!Kyze.PathsEqual.Equals(Path.GetFileName(text), "bindings.ini"))
			{
				throw new IOException("PATH");
			}
			return text;
		}
		else
		{
			if (!this.Script())
			{
				return "";
			}
			return Kyze.EngineBindings(Kyze.Local(this.prefs.root));
		}
	}
	private object ReadBindings()
	{
		string text = this.BindFile();
		bool flag;
		string text2 = string.IsNullOrEmpty(text) ? "" : Kyze.Ini(text, out flag);
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (object obj in Kyze.Entry.Matches(text2))
		{
			Match match = (Match)obj;
			dictionary[match.Groups[2].Value] = match.Groups[3].Value;
		}
		return new
		{
			file = text,
			exists = File.Exists(text),
			values = dictionary,
			revision = Kyze.Digest(text + "\0" + text2),
			custom = !string.IsNullOrEmpty(this.prefs.bindings),
			evidence = (this.Script() ? Kyze.InputEvidence(this.prefs.root, text) : null)
		};
	}
	private object WriteBindings(Kyze.Command request)
	{
		this.Idle();
		string file = this.BindFile();
		Kyze.StoreBindings(file, request);
		this.Note("✓ bindings.ini");
		return this.ReadBindings();
	}
	private static void StoreBindings(string file, Kyze.Command request)
	{
		if (string.IsNullOrEmpty(file) || !request.yes || request.changes == null || request.changes.Count == 0)
		{
			throw new Exception("PATH");
		}
		Kyze.NoLink(Path.GetDirectoryName(file));
		if (File.Exists(file))
		{
			Kyze.NoLink(file);
		}
		bool flag;
		string text = Kyze.Ini(file, out flag);
		if (request.revision != Kyze.Digest(file + "\0" + text))
		{
			throw new Exception("STALE");
		}
		Dictionary<string, string> pending = new Dictionary<string, string>(request.changes, StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, string> keyValuePair in pending)
		{
			if (!Regex.IsMatch(keyValuePair.Key, "\\A[A-Za-z]{1,32}\\z") || !Regex.IsMatch(keyValuePair.Value, "\\A[a-zA-Z0-9 .,+=_\\-]{1,130}\\z") || string.IsNullOrWhiteSpace(keyValuePair.Value))
			{
				throw new Exception(keyValuePair.Key + " ?");
			}
			if (keyValuePair.Value.Trim() != keyValuePair.Value)
			{
				throw new Exception("INI");
			}
			double num;
			if ((keyValuePair.Key == "Sensitivity" || keyValuePair.Key == "AimSensitivity") && (!double.TryParse(keyValuePair.Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out num) || num <= 0.0))
			{
				throw new Exception("BIND_NUMBER");
			}
		}
		HashSet<string> written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string text2 = Kyze.Entry.Replace(text, delegate(Match m)
		{
			string value = m.Groups[2].Value;
			if (!pending.ContainsKey(value))
			{
				return m.Value;
			}
			if (!written.Add(value))
			{
				throw new Exception("Duplicate • " + value);
			}
			return m.Groups[1].Value + pending[value] + m.Groups[4].Value;
		});
		string text3 = (text.Contains("\n") && !text.Contains("\r\n")) ? "\n" : "\r\n";
		foreach (KeyValuePair<string, string> keyValuePair2 in pending)
		{
			if (!written.Contains(keyValuePair2.Key))
			{
				if (text2 != "" && !text2.EndsWith("\n"))
				{
					text2 += text3;
				}
				string text4 = text2;
				text2 = string.Concat(new string[]
				{
					text4,
					keyValuePair2.Key,
					" = ",
					keyValuePair2.Value,
					text3
				});
			}
		}
		if (Encoding.UTF8.GetByteCount(text2) > 262141)
		{
			throw new InvalidDataException("INI");
		}
		if (text2 != text)
		{
			Kyze.Atomic(file, text2, Kyze.Backup(Path.GetDirectoryName(file), "bindings.ini"), flag);
		}
		bool flag2;
		string text5 = Kyze.Ini(file, out flag2);
		Dictionary<string, string> read = Kyze.Parse(text5);
		if (!string.Equals(text5, text2, StringComparison.Ordinal) || flag2 != flag || pending.Any((KeyValuePair<string, string> v) => !read.ContainsKey(v.Key.ToLowerInvariant()) || read[v.Key.ToLowerInvariant()] != v.Value))
		{
			throw new IOException("BIND_VERIFY");
		}
	}
	private string PickFile(string filter)
	{
		string result;
		using (OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Filter = filter,
			CheckFileExists = true,
			RestoreDirectory = true
		})
		{
			result = ((this.SelectDialog(openFileDialog) == DialogResult.OK) ? Kyze.Local(openFileDialog.FileName) : "");
		}
		return result;
	}
	private void Export(string name, string data)
	{
		using (SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			FileName = name,
			RestoreDirectory = true,
			OverwritePrompt = true,
			Filter = this.NativeText(new string[]
			{
				"Texto",
				"Text",
				"Texto",
				"文本",
				"Текст",
				"Metin"
			}) + "|*.txt"
		})
		{
			if (this.SelectDialog(saveFileDialog) == DialogResult.OK)
			{
				File.WriteAllText(saveFileDialog.FileName, data, Encoding.UTF8);
			}
		}
	}
	private string ArchiveDir()
	{
		return Kyze.ArchiveAt(this.prefs.root);
	}
	private static string ArchiveAt(string root)
	{
		return Path.Combine(Kyze.Store, "Backups", Kyze.Digest(Kyze.Local(root).ToLowerInvariant()).Replace('/', '_').Substring(0, 18));
	}
	private static void NoLink(string path)
	{
		if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != (FileAttributes)0)
		{
			throw new IOException("Link • " + path);
		}
	}
	private static IEnumerable<string> Tree(string root)
	{
		Kyze.NoLink(root);
		foreach (string f in Directory.EnumerateFiles(root))
		{
			Kyze.NoLink(f);
			yield return f;
		}
		foreach (string d in Directory.EnumerateDirectories(root))
		{
			foreach (string f2 in Kyze.Tree(d))
			{
				yield return f2;
			}
		}
		yield break;
	}
	private static string[] History(string folder)
	{
		if (!Directory.Exists(folder))
		{
			return new string[0];
		}
		return (from x in Directory.GetFiles(folder, "Saves-*.zip")
		orderby x descending
		select Path.GetFileName(x)).ToArray<string>();
	}
	private static string Archive(string dir, string prefix, string dest)
	{
		if (!Directory.Exists(dir) || !Kyze.Tree(dir).Any<string>())
		{
			throw new IOException("EMPTY");
		}
		Directory.CreateDirectory(dest);
		string text = prefix + "-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff") + ".zip";
		string text2 = Path.Combine(dest, text);
		if (Path.GetFullPath(dest).StartsWith(Path.GetFullPath(dir) + "\\", StringComparison.OrdinalIgnoreCase))
		{
			throw new Exception("PATH");
		}
		string text3 = text2 + ".partial";
		using (ZipArchive zipArchive = ZipFile.Open(text3, ZipArchiveMode.Create))
		{
			foreach (string text4 in Kyze.Tree(dir))
			{
				zipArchive.CreateEntryFromFile(text4, text4.Substring(dir.Length + 1), CompressionLevel.Fastest);
			}
		}
		File.Move(text3, text2);
		return text;
	}
	private static void ExtractSaves(string path, string dest)
	{
		long num = 1073741824L;
		using (ZipArchive zipArchive = ZipFile.OpenRead(path))
		{
			if (zipArchive.Entries.Count > 4000)
			{
				throw new IOException("ZIP");
			}
			foreach (ZipArchiveEntry zipArchiveEntry in zipArchive.Entries)
			{
				string text = zipArchiveEntry.FullName.Replace('/', '\\');
				if (text.Split(new char[]
				{
					'\\'
				}).Any((string x) => x == ".." || x == "." || x.Contains(":") || x.EndsWith(" ") || x.EndsWith(".")) || Path.IsPathRooted(text))
				{
					throw new IOException("ZIP");
				}
				string fullPath = Path.GetFullPath(Path.Combine(dest, text));
				if (!fullPath.StartsWith(dest + "\\", StringComparison.OrdinalIgnoreCase))
				{
					throw new IOException("ZIP");
				}
				if (!text.EndsWith("\\"))
				{
					if (zipArchiveEntry.Length > num)
					{
						throw new IOException("ZIP");
					}
					Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
					using (Stream stream = zipArchiveEntry.Open())
					{
						using (FileStream fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
						{
							byte[] array = new byte[65536];
							int num2;
							while ((num2 = stream.Read(array, 0, array.Length)) > 0)
							{
								num -= (long)num2;
								if (num < 0L)
								{
									throw new IOException("ZIP");
								}
								fileStream.Write(array, 0, num2);
							}
						}
					}
				}
			}
		}
	}
	private static void CopyFiles(string from, string to, bool replace)
	{
		string text = Path.GetFullPath(from).TrimEnd(new char[]
		{
			'\\'
		}) + "\\";
		string text2 = Path.GetFullPath(to).TrimEnd(new char[]
		{
			'\\'
		}) + "\\";
		if (text.StartsWith(text2, StringComparison.OrdinalIgnoreCase) || text2.StartsWith(text, StringComparison.OrdinalIgnoreCase))
		{
			throw new IOException("PATH");
		}
		foreach (string text3 in Kyze.Tree(from))
		{
			string text4 = Path.Combine(to, text3.Substring(from.Length + 1));
			if (replace || !File.Exists(text4))
			{
				Directory.CreateDirectory(Path.GetDirectoryName(text4));
				File.Copy(text3, text4, replace);
			}
		}
	}
	private object Extra(Kyze.Command r)
	{
		string action;
		switch (action = r.action)
		{
		case "winDrag":
			this.ui.BeginInvoke(new Action(delegate
			{
				Kyze.ReleaseCapture();
				Kyze.SendMessage(this.window, 161, 2, IntPtr.Zero);
			}));
			return true;
		case "winMin":
			this.ui.BeginInvoke(new Action(delegate
			{
				if (this.shell != null && !this.shell.IsDisposed)
				{
					this.shell.WindowState = FormWindowState.Minimized;
				}
			}));
			return true;
		case "winMax":
			this.ui.BeginInvoke(new Action(delegate
			{
				if (this.shell != null && !this.shell.IsDisposed)
				{
					this.shell.WindowState = (this.shell.WindowState == FormWindowState.Maximized) ? FormWindowState.Normal : FormWindowState.Maximized;
				}
			}));
			return true;
		case "winClose":
			this.ui.BeginInvoke(new Action(delegate
			{
				if (this.shell != null && !this.shell.IsDisposed)
				{
					this.shell.Close();
				}
			}));
			return true;
		case "visit":
		case "paging":
		case "portTool":
		case "releaseList":
		case "browseTransfer":
			return this.OpenDesktop(r);
		case "archiveFolder":
		{
			string path = Kyze.ArchiveAt(this.AllowedDir(r.destination));
			if (!Directory.Exists(path))
			{
				throw new Exception("FOLDER");
			}
			return this.OpenDirectory(path);
		}
		case "editionZip":
			return this.ShowEdition();
		case "bindings":
			return this.ReadBindings();
		case "saveBindings":
			return this.WriteBindings(r);
		case "chooseBindings":
		{
			this.Idle();
			string text = r.yes ? "" : this.PickFile("bindings.ini|bindings.ini");
			if (text != "" && !Kyze.PathsEqual.Equals(Path.GetFileName(text), "bindings.ini"))
			{
				throw new IOException("PATH");
			}
			if (r.yes || text != "")
			{
				this.prefs.bindings = text;
				this.Save();
			}
			return this.ReadBindings();
		}
		case "importTime":
		{
			this.Idle();
			string text2 = this.PickFile("preferences.txt|preferences.txt");
			if (text2 != "")
			{
				this.prefs.seconds = Math.Max(this.prefs.seconds, Kyze.Legacy(File.ReadAllLines(text2)));
				this.prefs.imported = true;
				this.Save();
			}
			return this.State();
		}
		case "activate":
			this.Idle();
			if (!this.prefs.roots.Contains(r.value) || !File.Exists(Path.Combine(Kyze.Local(r.value), "kyze.cmd")))
			{
				throw new Exception("PATH");
			}
			this.prefs.root = Kyze.Local(r.value);
			this.prefs.game = Kyze.GameFolder(this.prefs.root);
			this.prefs.bindings = "";
			this.Save();
			return this.State();
		case "export":
			this.Export((r.key == "logs") ? "kyze-logs.txt" : "kyze-diagnostic.txt", r.value);
			return true;
		case "notify":
			this.Balloon(this.NativeText(new string[]
			{
				"Teste de notificação de atualização do KYZE.",
				"KYZE update notification test.",
				"Prueba de notificación de actualización de KYZE.",
				"KYZE 更新通知测试。",
				"Проверка уведомлений об обновлениях KYZE.",
				"KYZE güncelleme bildirimi testi."
			}));
			return true;
		case "updates":
			this.CheckRelease();
			return true;
		case "graphicsFile":
			return this.ConfigFile(r);
		case "gpuSettings":
			Process.Start("ms-settings:display-advancedgraphics");
			return true;
		case "checkExtras":
			return this.CheckExtras();
		case "prepareShaders":
			return this.PrepareShaders(r.value);
		case "cancelPrepare":
			return this.CancelPrepare();
		case "dismissPrepare":
			lock (this.prepLock)
			{
				if (this.prepStatus != "running")
				{
					this.prepStatus = "idle";
					this.prepLine = "";
					this.prepDone = 0;
					this.prepTotal = 0;
				}
			}
			return true;
		}
		return this.TransferJob(r);
	}
	private object CheckExtras()
	{
		string eng = this.Port("engine");
		Func<string, bool> has = delegate(string rel)
		{
			return !string.IsNullOrEmpty(eng) && File.Exists(Path.Combine(eng, rel));
		};
		return new
		{
			viceHook = has("ViceHook.dll"),
			viseCore = has("vise_core.dll"),
			winmm = has("winmm.dll"),
			xinput = has("xinput1_4.dll"),
			arabic = has("gtavi_ar_dict.bin") && has("gtavi_ar_font.cfx"),
			d3d12 = has("D3D12\\D3D12Core.dll"),
			sdl3 = has("SDL3.dll"),
			xess = has("xess\\libxess.dll"),
			fsr = has("fsr\\amd_fidelityfx_upscaler_dx12.dll"),
			dlss = has("dlss\\nvngx_dlss.dll"),
			streamline = has("streamline\\sl.interposer.dll"),
			optiscaler = has("optiscaler\\OptiScaler.ini") || has("optiscaler\\nvngx.dll"),
			mfg = has("mfg\\MFGUnlocker.dll")
		};
	}
	private object PrepState()
	{
		lock (this.prepLock)
		{
			double elapsed = 0.0;
			if (this.prepStart != DateTime.MinValue)
			{
				DateTime end = (this.prepStatus == "running") ? DateTime.UtcNow : ((this.prepEnd != DateTime.MinValue) ? this.prepEnd : DateTime.UtcNow);
				elapsed = Math.Max(0.0, (end - this.prepStart).TotalSeconds);
			}
			double eta = -1.0;
			if (this.prepStatus == "running" && this.prepPhase == "preparing" && this.prepTotal > 0 && this.prepDone > 0 && this.prepDone < this.prepTotal)
			{
				DateTime ps = (this.prepPhaseStart != DateTime.MinValue) ? this.prepPhaseStart : this.prepStart;
				double phaseElapsed = Math.Max(0.0, (DateTime.UtcNow - ps).TotalSeconds);
				if (phaseElapsed > 1.0)
				{
					eta = (phaseElapsed / (double)this.prepDone) * (double)(this.prepTotal - this.prepDone);
				}
			}
			return new
			{
				status = this.prepStatus,
				phase = this.prepPhase,
				mode = this.prepMode,
				line = this.prepLine,
				files = this.prepFiles,
				done = this.prepDone,
				total = this.prepTotal,
				elapsed = elapsed,
				eta = eta
			};
		}
	}
	private void OnPrepLine(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return;
		}
		string clean = System.Text.RegularExpressions.Regex.Replace(raw, "\x1B\\[[0-9;]*[A-Za-z]", "").Trim();
		if (clean.Length == 0)
		{
			return;
		}
		lock (this.prepLock)
		{
			System.Text.RegularExpressions.Match prog = System.Text.RegularExpressions.Regex.Match(clean, "^PROGRESS\\s+(\\d+)/(\\d+)$");
			if (prog.Success)
			{
				int a;
				int b;
				if (int.TryParse(prog.Groups[1].Value, out a) && int.TryParse(prog.Groups[2].Value, out b) && b > 0)
				{
					if (this.prepPhase != "preparing")
					{
						this.prepPhase = "preparing";
						this.prepPhaseStart = DateTime.UtcNow;
					}
					this.prepDone = Math.Min(a, b);
					this.prepTotal = b;
					this.prepLine = string.Format("Preparing shader pipelines: {0} / {1}", this.prepDone, this.prepTotal);
					return;
				}
			}
			System.Text.RegularExpressions.Match scan = System.Text.RegularExpressions.Regex.Match(clean, "files scanned:\\s*(\\d+),\\s*unique shaders:\\s*(\\d+),\\s*processed:\\s*(\\d+)");
			if (scan.Success)
			{
				int files;
				int uniq;
				int proc;
				if (int.TryParse(scan.Groups[1].Value, out files) && int.TryParse(scan.Groups[2].Value, out uniq) && int.TryParse(scan.Groups[3].Value, out proc))
				{
					this.prepPhase = "scanning";
					this.prepFiles = files;
					this.prepDone = proc;
					this.prepTotal = 0;
					this.prepLine = string.Format("Scanning game archives — Files: {0} · Unique shaders: {1} · Processed: {2}", files, uniq, proc);
					return;
				}
			}
			this.prepLine = (clean.Length > 140) ? (clean.Substring(0, 140) + "…") : clean;
		}
	}
	private bool CancelPrepare()
	{
		Process p = null;
		lock (this.prepLock)
		{
			if (this.prepProc != null && !this.prepProc.HasExited)
			{
				p = this.prepProc;
				this.prepStatus = "cancelled";
				this.prepEnd = DateTime.UtcNow;
			}
		}
		if (p != null)
		{
			try
			{
				p.Kill();
			}
			catch
			{
			}
			this.Note("■ prepare-shaders cancelled");
		}
		return true;
	}
	private bool PrepareShaders(string mode)
	{
		this.Idle();
		lock (this.prepLock)
		{
			if (this.prepStatus == "running" && this.prepProc != null && !this.prepProc.HasExited)
			{
				return true;
			}
		}
		string m = (mode ?? "balanced").Trim().ToLowerInvariant();
		if (m != "fast" && m != "balanced" && m != "full")
		{
			throw new Exception("Invalid prepare mode");
		}
		string exe = this.Port("engine\\kyze.exe");
		if (!File.Exists(exe))
		{
			exe = this.Port("bin\\kyze.exe");
		}
		if (!File.Exists(exe))
		{
			throw new Exception("kyze.exe not found");
		}
		string gameFile = this.Port("game-dir.txt");
		if (!File.Exists(gameFile))
		{
			throw new Exception("Missing game-dir.txt");
		}
		string gameDir = File.ReadAllLines(gameFile)[0].Trim();
		if (string.IsNullOrEmpty(gameDir) || !Directory.Exists(gameDir))
		{
			throw new Exception("Invalid game directory");
		}
		string root = this.prefs.root.TrimEnd('\\');
		string cacheDir = Path.Combine(root, "cache-kyze");
		string srDir = Path.Combine(Path.GetDirectoryName(exe), "shader-replace-softrt");
		ProcessStartInfo psi = new ProcessStartInfo(exe, string.Format("prepare-shaders \"{0}\" --console series-s --prepare-mode {1}", gameDir, m))
		{
			WorkingDirectory = root,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		psi.EnvironmentVariables["LARP_CACHE_DIR"] = cacheDir;
		psi.EnvironmentVariables["LARP_SOFT_RT"] = "1";
		psi.EnvironmentVariables["LARP_SOFT_RT_MISS"] = "1";
		psi.EnvironmentVariables["LARP_ALLOW_NO_RT"] = "1";
		psi.EnvironmentVariables["LARP_SHADER_REPLACE"] = srDir;
		Process proc = new Process();
		proc.StartInfo = psi;
		proc.EnableRaisingEvents = true;
		proc.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
		{
			this.OnPrepLine(e.Data);
		};
		proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
		{
			this.OnPrepLine(e.Data);
		};
		proc.Exited += delegate(object s, EventArgs e)
		{
			lock (this.prepLock)
			{
				if (this.prepStatus == "running")
				{
					int code = 0;
					try
					{
						code = proc.ExitCode;
					}
					catch
					{
						code = 1;
					}
					this.prepStatus = (code == 0) ? "done" : "failed";
					if (code == 0 && this.prepTotal > 0)
					{
						this.prepDone = this.prepTotal;
					}
					this.prepEnd = DateTime.UtcNow;
				}
				this.prepProc = null;
			}
			try
			{
				proc.Dispose();
			}
			catch
			{
			}
		};
		lock (this.prepLock)
		{
			this.prepStatus = "running";
			this.prepPhase = "scanning";
			this.prepMode = m;
			this.prepLine = "Starting shader scan (" + m + ")…";
			this.prepFiles = 0;
			this.prepDone = 0;
			this.prepTotal = 0;
			this.prepStart = DateTime.UtcNow;
			this.prepPhaseStart = DateTime.MinValue;
			this.prepEnd = DateTime.MinValue;
			this.prepProc = proc;
		}
		proc.Start();
		proc.BeginOutputReadLine();
		proc.BeginErrorReadLine();
		this.Note("▶ prepare-shaders (" + m + ")");
		return true;
	}
	private void Balloon(string text)
	{
		this.tray.ShowBalloonTip(5000, "KyzeLauncher", text, ToolTipIcon.Info);
	}
	private void SocialTick()
	{
		if (this.prefs.notify && DateTime.UtcNow >= this.nextCheck)
		{
			this.CheckRelease();
		}
		if (!this.prefs.discord || !this.GameLive())
		{
			if (this.rpc != null)
			{
				this.CloseRpc();
			}
			this.rpcState = "idle";
			return;
		}
		if (this.rpc != null && !this.rpc.IsConnected)
		{
			this.CloseRpc();
		}
		if (!this.inRpc && this.rpc == null && DateTime.UtcNow >= this.nextRpc)
		{
			this.ConnectDiscord();
		}
	}
	private async void CheckRelease()
	{
		if (!this.checking)
		{
			this.nextCheck = DateTime.UtcNow.AddMinutes(30.0);
			this.checking = true;
			try
			{
				Kyze.Release item = await Task.Run<Kyze.Release>(delegate()
				{
					HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/itsKyze/kyze/releases/latest");
					httpWebRequest.UserAgent = "Kyze-Launcher/1.0";
					httpWebRequest.Timeout = 9000;
					httpWebRequest.ReadWriteTimeout = 9000;
					Kyze.Release result;
					using (WebResponse response = httpWebRequest.GetResponse())
					{
						using (StreamReader streamReader = new StreamReader(response.GetResponseStream()))
						{
							result = Kyze.Json().Deserialize<Kyze.Release>(streamReader.ReadToEnd());
						}
					}
					return result;
				});
				if (item == null || string.IsNullOrWhiteSpace(item.tag_name))
				{
					throw new Exception("Release");
				}
				if (item.body == null)
				{
					item.body = "";
				}
				Version v;
				Version v2;
				if (this.prefs.notify && !this.quitting && this.Has("kyze.cmd") && (this.latest == null || this.latest.tag_name != item.tag_name) && System.Version.TryParse(Kyze.BuildAt(this.prefs.root).TrimStart(new char[]
				{
					'v'
				}).Split(new char[]
				{
					'-'
				})[0], out v) && System.Version.TryParse(item.tag_name.TrimStart(new char[]
				{
					'v'
				}).Split(new char[]
				{
					'-'
				})[0], out v2) && v2 > v)
				{
					this.Balloon("KYZE " + Kyze.BuildAt(this.prefs.root) + " → " + item.tag_name);
				}
				this.latest = item;
				this.Note("GitHub • " + item.tag_name);
			}
			catch
			{
				this.latest = new Kyze.Release
				{
					tag_name = "!"
				};
				this.Note("GitHub • Offline");
			}
			finally
			{
				this.checking = false;
			}
		}
	}
	private static void PipeSend(Stream stream, int op, object value)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(Kyze.Json().Serialize(value));
		using (BinaryWriter binaryWriter = new BinaryWriter(stream, Encoding.UTF8, true))
		{
			binaryWriter.Write(op);
			binaryWriter.Write(bytes.Length);
			binaryWriter.Write(bytes);
		}
	}
	private static async Task<string> PipeReply(NamedPipeClientStream pipe)
	{
		Task<string> t = Task.Run<string>(delegate()
		{
			string @string;
			using (BinaryReader binaryReader = new BinaryReader(pipe, Encoding.UTF8, true))
			{
				if (binaryReader.ReadInt32() != 1)
				{
					throw new IOException();
				}
				int num = binaryReader.ReadInt32();
				if (num < 1 || num > 1048576)
				{
					throw new IOException();
				}
				@string = Encoding.UTF8.GetString(binaryReader.ReadBytes(num));
			}
			return @string;
		});
		if (await Task.WhenAny(new Task[]
		{
			t,
			Task.Delay(3500)
		}) != t)
		{
			throw new IOException();
		}
		return await t;
	}
	private void CloseRpc()
	{
		if (this.rpc != null)
		{
			try
			{
				this.rpc.Dispose();
			}
			catch
			{
			}
			this.rpc = null;
		}
		this.nextRpc = DateTime.MinValue;
		this.rpcState = "idle";
	}
	private async void ConnectDiscord()
	{
		this.inRpc = true;
		this.rpcState = "connecting";
		this.nextRpc = DateTime.UtcNow.AddSeconds(30.0);
		NamedPipeClientStream pipe = null;
		try
		{
			pipe = await Task.Run<NamedPipeClientStream>(delegate()
			{
				for (int i = 0; i < 10; i++)
				{
					NamedPipeClientStream namedPipeClientStream = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut, PipeOptions.Asynchronous);
					try
					{
						namedPipeClientStream.Connect(90);
						return namedPipeClientStream;
					}
					catch
					{
						namedPipeClientStream.Dispose();
					}
				}
				throw new IOException();
			});
			Kyze.PipeSend(pipe, 0, new
			{
				v = 1,
				client_id = "1586858649962160191"
			});
			string hello = await Kyze.PipeReply(pipe);
			if (!hello.Contains("READY") || !this.prefs.discord || !this.GameLive())
			{
				throw new IOException();
			}
			var activity = new
			{
				details = (this.prefs.lang == "ar") ? "يلعب عبر KyzeLauncher" : "Playing on KyzeLauncher",
				timestamps = new
				{
					start = (long)(this.launchTime.ToUniversalTime() - new DateTime(1970, 1, 1)).TotalSeconds
				},
				assets = new
				{
					large_image = "gta_vi",
					large_text = "Grand Theft Auto VI · KYZE"
				},
				buttons = new[]
				{
					new
					{
						label = "GitHub",
						url = "https://github.com/itsKyze/kyze"
					}
				}
			};
			Kyze.PipeSend(pipe, 1, new
			{
				cmd = "SET_ACTIVITY",
				args = new
				{
					pid = Process.GetCurrentProcess().Id,
					activity = activity
				},
				nonce = Guid.NewGuid().ToString()
			});
			string response = await Kyze.PipeReply(pipe);
			if (response.Contains("ERROR") || !response.Contains("SET_ACTIVITY") || !this.prefs.discord || !this.GameLive())
			{
				throw new IOException();
			}
			this.rpc = pipe;
			this.rpcState = "ok";
		}
		catch
		{
			if (pipe != null)
			{
				pipe.Dispose();
			}
			this.rpcState = "offline";
		}
		finally
		{
			this.inRpc = false;
		}
	}
	private object ConfigFile(Kyze.Command r)
	{
		this.Idle();
		if (!this.Has("data\\7952987A\\settings.ini"))
		{
			throw new Exception("PATH");
		}
		string text = this.Port("data\\7952987A\\settings.ini");
		if (r.key == "export")
		{
			using (SaveFileDialog saveFileDialog = new SaveFileDialog
			{
				FileName = "settings.ini",
				Filter = "INI|*.ini",
				RestoreDirectory = true
			})
			{
				if (this.SelectDialog(saveFileDialog) != DialogResult.OK)
				{
					return false;
				}
				File.Copy(text, saveFileDialog.FileName, false);
			}
			return true;
		}
		if (r.key == "recommended")
		{
			text = this.Port("launcher\\settings-recomendado.ini");
		}
		else if (r.key == "previous")
		{
			string directoryName = Path.GetDirectoryName(text);
			text = (from x in Directory.GetFiles(directoryName, "settings.ini.kyze-*.bak")
			orderby x descending
			select x).FirstOrDefault<string>();
		}
		else
		{
			text = this.PickFile("INI|*.ini;*.bak");
		}
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		if (!File.Exists(text))
		{
			throw new IOException("INI");
		}
		bool flag;
		return Kyze.Parse(Kyze.Ini(text, out flag));
	}
	[DllImport("user32.dll")]
	private static extern bool IsIconic(IntPtr h);
	private IntPtr LowerLauncher()
	{
		IntPtr intPtr = this.FindWindow();
		if (this.hidden || intPtr == IntPtr.Zero || Kyze.IsIconic(intPtr))
		{
			return IntPtr.Zero;
		}
		Kyze.ShowWindow(intPtr, 6);
		return intPtr;
	}
	private void ReturnToLauncher(IntPtr h)
	{
		if (!this.hidden && h != IntPtr.Zero && Kyze.IsWindow(h))
		{
			Kyze.ShowWindow(h, 9);
			this.FitShell();
			Kyze.SetForegroundWindow(h);
		}
	}
	private DialogResult SelectDialog(CommonDialog dialog)
	{
		this.folderRequest++;
		if (this.shell != null && !this.shell.IsDisposed && this.shell.Visible && this.shell.WindowState != FormWindowState.Minimized)
		{
			return dialog.ShowDialog(this.shell);
		}
		IntPtr h = this.LowerLauncher();
		DialogResult result;
		try
		{
			using (Form form = new Form
			{
				ShowInTaskbar = false,
				TopMost = true,
				StartPosition = FormStartPosition.Manual,
				FormBorderStyle = FormBorderStyle.None,
				Opacity = 0.0,
				Width = 1,
				Height = 1
			})
			{
				form.Bounds = Kyze.FitArea(this.ShellArea(), form.Bounds, true);
				form.Show();
				form.Activate();
				Kyze.SetForegroundWindow(form.Handle);
				result = dialog.ShowDialog(form);
			}
		}
		finally
		{
			this.ReturnToLauncher(h);
		}
		return result;
	}
	private static object ShellMember(object instance, string member, params object[] args)
	{
		return instance.GetType().InvokeMember(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.InvokeMethod | BindingFlags.GetProperty, null, instance, args);
	}
	private static void ReleaseShell(object obj)
	{
		if (obj != null && Marshal.IsComObject(obj))
		{
			Marshal.ReleaseComObject(obj);
		}
	}
	private static IntPtr ExplorerFor(string dir)
	{
		object obj = null;
		object obj2 = null;
		try
		{
			obj = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
			obj2 = Kyze.ShellMember(obj, "Windows", new object[0]);
			int num = Convert.ToInt32(Kyze.ShellMember(obj2, "Count", new object[0]));
			for (int i = num - 1; i >= 0; i--)
			{
				object obj3 = null;
				try
				{
					obj3 = Kyze.ShellMember(obj2, "Item", new object[]
					{
						i
					});
					Uri uri;
					if (Uri.TryCreate(Convert.ToString(Kyze.ShellMember(obj3, "LocationURL", new object[0])), UriKind.Absolute, out uri) && uri.IsFile)
					{
						if (Kyze.PathsEqual.Equals(uri.LocalPath.TrimEnd(new char[]
						{
							'\\'
						}), dir.TrimEnd(new char[]
						{
							'\\'
						})))
						{
							IntPtr intPtr = new IntPtr(Convert.ToInt64(Kyze.ShellMember(obj3, "HWND", new object[0])));
							if (Kyze.IsWindow(intPtr))
							{
								return intPtr;
							}
						}
					}
				}
				catch
				{
				}
				finally
				{
					Kyze.ReleaseShell(obj3);
				}
			}
		}
		catch
		{
		}
		finally
		{
			Kyze.ReleaseShell(obj2);
			Kyze.ReleaseShell(obj);
		}
		return IntPtr.Zero;
	}
	private async void FocusDirectory(string path, int request)
	{
		try
		{
			for (int i = 0; i < 12; i++)
			{
				await Task.Delay(180);
				if (this.quitting || this.folderRequest != request)
				{
					break;
				}
				IntPtr handle = Kyze.ExplorerFor(path);
				if (!(handle == IntPtr.Zero))
				{
					if (Kyze.IsIconic(handle))
					{
						Kyze.ShowWindow(handle, 9);
					}
					if (Kyze.SetForegroundWindow(handle))
					{
						break;
					}
				}
			}
		}
		catch
		{
		}
	}
	private bool OpenDirectory(string path)
	{
		if (!Directory.Exists(path))
		{
			throw new IOException("FOLDER");
		}
		IntPtr h = this.LowerLauncher();
		bool result;
		try
		{
			string fileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
			Process.Start(new ProcessStartInfo(fileName, "/n,\"" + path.TrimEnd(new char[]
			{
				'\\'
			}) + "\"")
			{
				UseShellExecute = true
			});
			this.FocusDirectory(path, ++this.folderRequest);
			result = true;
		}
		catch
		{
			this.ReturnToLauncher(h);
			throw;
		}
		return result;
	}
	private static bool LaunchLink(string value)
	{
		if (!new string[]
		{
			"https://github.com/itsKyze/kyze/releases",
			"https://github.com/itsKyze/kyze",
			"https://libertycity.net/files/gta-6/",
			"https://github.com/apex-compute/ANR",
			"https://github.com/optiscaler/OptiScaler-nightly/releases",
			"https://www.nvidia.com/Download/index.aspx",
			"https://www.amd.com/en/support/download/drivers.html",
			"https://www.intel.com/content/www/us/en/download-center/home.html"
		}.Contains(value) && !(value == "https://ko-fi.com/"))
		{
			return false;
		}
		Process.Start(new ProcessStartInfo(value)
		{
			UseShellExecute = true
		});
		return true;
	}
	private string ToolPath(string tool)
	{
		if (!this.Has("kyze.cmd"))
		{
			return "";
		}
		string[] source = (tool == "nvidia") ? new string[]
		{
			"fix-nvidia-crash-ADMIN.cmd",
			"fix-nvidia-crash-1024-ADMIN.cmd",
			"bin\\tools\\fix-nvidia-crash-ADMIN.cmd",
			"bin\\botoes\\fix-nvidia-crash-ADMIN.cmd"
		} : new string[]
		{
			"bin\\download-xess.ps1",
			"bin\\tools\\download-xess.cmd",
			"baixar-xess.cmd",
			"bin\\baixar-xess.ps1",
			"bin\\botoes\\baixar-xess.cmd"
		};
		return source.FirstOrDefault(new Func<string, bool>(this.Has)) ?? "";
	}
	private object PortTools()
	{
		return new
		{
			xess = this.ToolPath("xess"),
			nvidia = this.ToolPath("nvidia")
		};
	}
	private bool LaunchTool(Kyze.Command r)
	{
		this.Idle();
		if (!r.yes || (!(r.key == "xess") && !(r.key == "nvidia")))
		{
			throw new Exception("Confirm");
		}
		string text = this.ToolPath(r.key);
		if (text == "" || text != r.value || !this.Script())
		{
			throw new Exception("TOOL");
		}
		string text2 = Kyze.Local(this.prefs.root);
		string text3 = Path.Combine(text2, text);
		Kyze.NoLink(text3);
		ProcessStartInfo processStartInfo = new ProcessStartInfo(text3)
		{
			WorkingDirectory = text2,
			UseShellExecute = true
		};
		if (text.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase))
		{
			processStartInfo.FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell\\v1.0\\powershell.exe");
			processStartInfo.Arguments = "-NoProfile -NoExit -File \"" + text3 + "\"";
		}
		if (r.key == "nvidia")
		{
			processStartInfo.Verb = "runas";
		}
		Process.Start(processStartInfo);
		this.Note("▶ " + text);
		return true;
	}
	private object OpenDesktop(Kyze.Command r)
	{
		string action;
		if ((action = r.action) != null)
		{
			if (action == "visit")
			{
				return Kyze.LaunchLink(r.value);
			}
			if (action == "portTool")
			{
				return this.LaunchTool(r);
			}
			if (action == "paging")
			{
				Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "SystemPropertiesAdvanced.exe"))
				{
					UseShellExecute = true
				});
				return true;
			}
			if (action == "releaseList")
			{
				return new Func<object>(() => Kyze.ReleaseHistory(r.yes));
			}
			if (action == "browseTransfer")
			{
				return this.BrowseTransfer(r);
			}
		}
		throw new Exception("Action");
	}
	private static object ReleaseHistory(bool force)
	{
		object result;
		lock (Kyze.listLock)
		{
			if (!force && Kyze.releaseList != null && DateTime.UtcNow < Kyze.listExpires)
			{
				result = Kyze.releaseList;
			}
			else
			{
				try
				{
					HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/itsKyze/kyze/releases?per_page=30");
					httpWebRequest.UserAgent = "Kyze-Launcher/1.0";
					httpWebRequest.Timeout = 9000;
					httpWebRequest.ReadWriteTimeout = 9000;
					using (WebResponse response = httpWebRequest.GetResponse())
					{
						using (StreamReader streamReader = new StreamReader(response.GetResponseStream()))
						{
							Kyze.Release[] array = Kyze.Json().Deserialize<Kyze.Release[]>(streamReader.ReadToEnd());
							foreach (Kyze.Release release in array)
							{
								release.body = (release.body ?? "");
								if (release.body.Length > 28000)
								{
									release.body = release.body.Substring(0, 28000) + "…";
								}
							}
							Kyze.releaseList = array;
							Kyze.listExpires = DateTime.UtcNow.AddMinutes(10.0);
							result = array;
						}
					}
				}
				catch
				{
					if (Kyze.releaseList == null)
					{
						throw new Exception("RELEASES");
					}
					result = Kyze.releaseList;
				}
			}
		}
		return result;
	}
	private static bool IsAccount(string dir)
	{
		Guid guid;
		return Guid.TryParseExact(Path.GetFileName(dir), "D", out guid);
	}
	private static string CleanFolder(string path)
	{
		string text = Kyze.Local(path).TrimEnd(new char[]
		{
			'\\'
		});
		if (text.Length < 4 || !Directory.Exists(text))
		{
			throw new IOException("PATH");
		}
		Kyze.NoLink(text);
		return text;
	}
	private object BrowseTransfer(Kyze.Command r)
	{
		if (r.key == "zip")
		{
			return this.PickFile("ZIP|*.zip");
		}
		if (!(r.key == "file"))
		{
			object result;
			using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog
			{
				ShowNewFolderButton = false,
				Description = (r.value ?? "KYZE")
			})
			{
				if (this.SelectDialog(folderBrowserDialog) != DialogResult.OK)
				{
					result = "";
				}
				else
				{
					string text = Kyze.CleanFolder(folderBrowserDialog.SelectedPath);
					this.selectedDirs.Add(text);
					result = text;
				}
			}
			return result;
		}
		string text2 = this.PickFile("KYZE|kyze.cmd");
		if (text2 == "")
		{
			return "";
		}
		string text3 = Kyze.CleanFolder(Path.GetDirectoryName(text2));
		this.selectedDirs.Add(text3);
		return text3;
	}
	private string AllowedDir(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			value = this.prefs.root;
		}
		if (!Kyze.PathsEqual.Equals(value, this.prefs.root) && !this.selectedDirs.Contains(value) && !this.prefs.roots.Contains(value, Kyze.PathsEqual))
		{
			throw new Exception("PATH");
		}
		return Kyze.CleanFolder(value);
	}
	private static bool IsPort(string path)
	{
		return File.Exists(Path.Combine(path, "kyze.cmd"));
	}
	private static string DataFolder(string input, bool dest)
	{
		if (Kyze.IsPort(input))
		{
			string text = Path.Combine(input, "data");
			if (!Directory.Exists(text))
			{
				throw new Exception("NO_DATA");
			}
			input = text;
		}
		if (Kyze.PathsEqual.Equals(Path.GetFileName(input), "data"))
		{
			string[] array = (from x in Directory.GetDirectories(input)
			where Regex.IsMatch(Path.GetFileName(x), "^[0-9A-Fa-f]{8}$")
			select x).ToArray<string>();
			if (array.Length > 1)
			{
				throw new Exception("MULTI");
			}
			if (array.Length == 1)
			{
				input = array[0];
			}
		}
		if (Regex.IsMatch(Path.GetFileName(input), "^[0-9A-Fa-f]{8}$") && (File.Exists(Path.Combine(input, "settings.ini")) || Directory.Exists(Path.Combine(input, "saves")) || Kyze.PathsEqual.Equals(Path.GetFileName(Path.GetDirectoryName(input)), "data")))
		{
			input = Path.Combine(input, "saves");
		}
		if (!dest || Kyze.PathsEqual.Equals(Path.GetFileName(input), "saves"))
		{
			return input;
		}
		if (Directory.Exists(Path.Combine(input, "saves")))
		{
			return Path.Combine(input, "saves");
		}
		if (Kyze.IsAccount(input))
		{
			DirectoryInfo parent = Directory.GetParent(input);
			if (parent != null && parent.Parent != null && Kyze.PathsEqual.Equals(parent.Parent.Name, "saves"))
			{
				return parent.Parent.FullName;
			}
		}
		throw new Exception("SAVE_DEST");
	}
	private static bool Slot(string path)
	{
		string fileName = Path.GetFileName(path);
		if (fileName.StartsWith("SettingsProfileSettings", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		Kyze.NoLink(path);
		if (Regex.IsMatch(fileName, "(?i)^(Player|SARC[0-9A-F]+|SaveGame[0-9]*)[~_][a-z0-9_-]+$"))
		{
			return Kyze.Tree(path).Any<string>();
		}
		return Directory.EnumerateDirectories(path).Any((string d) => Regex.IsMatch(Path.GetFileName(d), "^v[0-9]+$") && File.Exists(Path.Combine(d, "manifest")));
	}
	private static string[] Slots(string source)
	{
		if (!Directory.Exists(source))
		{
			throw new Exception("EMPTY");
		}
		Kyze.NoLink(source);
		if (Kyze.Slot(source))
		{
			return new string[]
			{
				source
			};
		}
		List<string> list = new List<string>
		{
			source
		};
		int num = 0;
		List<string[]> list2 = new List<string[]>();
		int num2 = 0;
		while (num2 < 9 && list.Count > 0)
		{
			List<string> list3 = new List<string>();
			foreach (string text in list)
			{
				if (++num > 5000)
				{
					throw new Exception("NARROW");
				}
				Kyze.NoLink(text);
				string[] array = (from x in Directory.GetDirectories(text)
				where !Path.GetFileName(x).StartsWith("SettingsProfileSettings", StringComparison.OrdinalIgnoreCase)
				select x).ToArray<string>();
				string[] array2 = array.Where(new Func<string, bool>(Kyze.Slot)).ToArray<string>();
				if (array2.Length > 0)
				{
					list2.Add(array2);
				}
				else if (Kyze.IsPort(text))
				{
					list3.Add(Kyze.DataFolder(text, false));
				}
				else
				{
					list3.AddRange(array);
				}
			}
			list = list3.Where(new Func<string, bool>(Directory.Exists)).ToList<string>();
			num2++;
		}
		if (list2.Count > 1)
		{
			throw new Exception("MULTI");
		}
		if (list2.Count == 0)
		{
			throw new Exception("NO_SLOTS");
		}
		return list2[0];
	}
	private static string TargetAccount(string dest, string chosen)
	{
		if (Kyze.IsAccount(chosen) && chosen.StartsWith(dest + "\\", StringComparison.OrdinalIgnoreCase))
		{
			return chosen.Substring(dest.Length + 1);
		}
		List<string> list = new List<string>();
		if (Directory.Exists(dest))
		{
			Kyze.NoLink(dest);
			string[] directories = Directory.GetDirectories(dest);
			if (directories.Any(new Func<string, bool>(Kyze.Slot)))
			{
				return "";
			}
			foreach (string text in directories)
			{
				Kyze.NoLink(text);
				if (Kyze.IsAccount(text))
				{
					list.Add(text);
				}
				else
				{
					list.AddRange(Directory.GetDirectories(text).Where(new Func<string, bool>(Kyze.IsAccount)));
				}
			}
		}
		if (list.Count > 1)
		{
			throw new Exception("MULTI");
		}
		if (list.Count == 1)
		{
			return list[0].Substring(dest.Length + 1);
		}
		if (Directory.Exists(dest) && Kyze.Tree(dest).Any<string>())
		{
			throw new Exception("SAVE_DEST");
		}
		string fileName = Path.GetFileName(Path.GetDirectoryName(dest));
		if (!Regex.IsMatch(fileName, "^[a-fA-F0-9]{8}$"))
		{
			throw new Exception("SAVE_DEST");
		}
		return Path.Combine("0009000000000001", "00000000-0000-0000-0000-0000" + fileName.ToLowerInvariant());
	}
	private static void CheckClosed()
	{
		Process[] processesByName = Process.GetProcessesByName("kyze");
		foreach (Process process in processesByName)
		{
			process.Dispose();
		}
		if (processesByName.Length > 0)
		{
			throw new Exception("BUSY");
		}
	}
	private static void MergeSaves(string source, string chosen, string dest, string archives)
	{
		if (Kyze.PathsEqual.Equals(dest, source) || source.StartsWith(dest + "\\", StringComparison.OrdinalIgnoreCase) || dest.StartsWith(source + "\\", StringComparison.OrdinalIgnoreCase))
		{
			throw new Exception("SAME");
		}
		string[] array = Kyze.Slots(source);
		string path = Kyze.TargetAccount(dest, chosen);
		string text = dest + ".new-" + Guid.NewGuid().ToString("N");
		string text2 = dest + ".old-" + Guid.NewGuid().ToString("N");
		bool flag = Directory.Exists(dest);
		Kyze.NoLink(Path.GetDirectoryName(dest));
		if (flag && Kyze.Tree(dest).Any<string>())
		{
			Kyze.Archive(dest, "Saves", archives);
		}
		try
		{
			Directory.CreateDirectory(text);
			if (flag)
			{
				Kyze.CopyFiles(dest, text, false);
			}
			foreach (string text3 in array)
			{
				string text4 = Path.Combine(text, path, Path.GetFileName(text3));
				if (Directory.Exists(text4))
				{
					Directory.Delete(text4, true);
				}
				Kyze.CopyFiles(text3, text4, false);
			}
			Kyze.CheckClosed();
			if (flag)
			{
				Directory.Move(dest, text2);
			}
			try
			{
				Directory.Move(text, dest);
			}
			catch
			{
				if (flag)
				{
					Directory.Move(text2, dest);
				}
				throw;
			}
		}
		finally
		{
			if (Directory.Exists(text))
			{
				Directory.Delete(text, true);
			}
		}
	}
	private static void TestTransferLayout()
	{
		string text = Path.Combine(Path.GetTempPath(), "KyzeCheck-" + Guid.NewGuid().ToString("N"));
		string text2 = Path.Combine(text, "input");
		string text3 = Path.Combine(text, "7952987A", "saves");
		string text4 = Path.Combine("0009000000000001", "00000000-0000-0000-0000-00007952987a");
		string path = "Player~33abc\\v8";
		string path2 = "SettingsProfileSettings~abc\\v1";
		string text5 = Path.Combine(text, "archive");
		string text6 = Path.Combine(text, "output");
		try
		{
			string text7 = Path.Combine(text2, text4, path);
			string text8 = Path.Combine(text3, text4, path2);
			Directory.CreateDirectory(text7);
			Directory.CreateDirectory(text8);
			File.WriteAllText(Path.Combine(text7, "manifest"), "save");
			File.WriteAllText(Path.Combine(text8, "manifest"), "settings");
			if (Kyze.Slots(text2).Length != 1 || Kyze.Slots(Path.Combine(text2, text4)).Length != 1)
			{
				throw new Exception("Slots");
			}
			string path3 = Kyze.Archive(text2, "Saves", text5);
			Directory.CreateDirectory(text6);
			Kyze.ExtractSaves(Path.Combine(text5, path3), text6);
			if (Kyze.Slots(text6).Length != 1 || !Kyze.PathsEqual.Equals(Kyze.TargetAccount(text3, text3), text4))
			{
				throw new Exception("Account");
			}
			if (!Process.GetProcessesByName("kyze").Any<Process>())
			{
				Kyze.MergeSaves(text6, text3, text3, Path.Combine(text, "safe"));
				if (File.ReadAllText(Path.Combine(text3, text4, path, "manifest")) != "save" || File.ReadAllText(Path.Combine(text8, "manifest")) != "settings" || Kyze.History(Path.Combine(text, "safe")).Length != 1)
				{
					throw new Exception("Restore");
				}
			}
		}
		finally
		{
			if (Directory.Exists(text))
			{
				Directory.Delete(text, true);
			}
		}
	}
	private object TransferJob(Kyze.Command r)
	{
		string target = this.AllowedDir(r.destination);
		string key = r.key;
		if (key != "save" && key != "mods")
		{
			throw new Exception("Action");
		}
		bool mods = key == "mods";
		if (mods && !Kyze.IsPort(target))
		{
			throw new Exception("PATH");
		}
		string dir = mods ? Path.Combine(target, "mods") : Kyze.DataFolder(target, true);
		string archives = Kyze.ArchiveAt(target);
		if (r.action == "inspect")
		{
			return new Func<object>(delegate()
			{
				if (mods)
				{
					return this.ReadMods(dir, r);
				}
				long num = 0L;
				int num2 = 0;
				if (Directory.Exists(dir))
				{
					foreach (string fileName in Kyze.Tree(dir))
					{
						num += new FileInfo(fileName).Length;
						num2++;
					}
				}
				return new
				{
					files = num2,
					size = num,
					history = Kyze.History(archives),
					path = dir
				};
			});
		}
		this.Idle();
		if (!r.yes)
		{
			throw new Exception("Confirm");
		}
		string source = "";
		if (r.action == "transfer")
		{
			if (string.IsNullOrEmpty(r.source))
			{
				throw new Exception("SOURCE");
			}
			source = this.AllowedDir(r.source);
		}
		if (r.action == "importFolder" || r.action == "importZip")
		{
			source = (string)this.BrowseTransfer(new Kyze.Command
			{
				key = ((r.action == "importZip") ? "zip" : "folder"),
				value = r.value
			});
			if (source == "")
			{
				return false;
			}
		}
		if (r.action == "restore")
		{
			source = Path.Combine(archives, Kyze.History(archives).Single((string x) => x == r.value));
		}
		this.fileWork = true;
		return new Func<object>(delegate()
		{
			try
			{
				Kyze.CheckClosed();
				string action;
				if ((action = r.action) != null)
				{
					switch (action)
					{
					case "backup":
						Kyze.Archive(dir, mods ? "Mods" : "Saves", archives);
						break;
					case "makeMods":
							if (!mods)
							{
								throw new Exception("PATH");
							}
							if (Directory.Exists(dir))
							{
								throw new Exception("MOD_EXISTS");
							}
							Directory.CreateDirectory(dir);
							break;
						case "transfer":
						case "importFolder":
							if (mods)
							{
								throw new Exception("PATH");
							}
							Kyze.MergeSaves(Kyze.DataFolder(source, false), target, dir, archives);
							break;
						case "restore":
						case "importZip":
						{
							if (mods)
							{
								throw new Exception("PATH");
							}
							string text = Path.Combine(Kyze.Store, "staging-" + Guid.NewGuid().ToString("N"));
							Directory.CreateDirectory(text);
							try
							{
								Kyze.ExtractSaves(source, text);
								Kyze.MergeSaves(text, target, dir, archives);
								break;
							}
							finally
							{
								Directory.Delete(text, true);
							}
							goto IL_1BE;
						}
						default:
							goto IL_1BE;
						}
						Kyze.diskExpires = DateTime.MinValue;
						this.ui.BeginInvoke(new Action(delegate()
						{
							this.Note("✓ " + r.action);
						}));
						return true;
				}
				IL_1BE:
				throw new Exception("Action");
			}
			finally
			{
				this.fileWork = false;
			}
			object result;
			return result;
		});
	}
	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr hwnd);
	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageTimeoutW", ExactSpelling = true)]
	private static extern IntPtr SendTitle(IntPtr h, uint msg, IntPtr w, string text, uint flags, uint ms, out IntPtr result);
	[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", ExactSpelling = true)]
	private static extern IntPtr SendIcon(IntPtr h, uint msg, IntPtr w, IntPtr icon, uint flags, uint ms, out IntPtr result);
	[DllImport("user32.dll")]
	private static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, Kyze.NameEvent callback, uint pid, uint tid, uint flags);
	[DllImport("user32.dll")]
	private static extern bool UnhookWinEvent(IntPtr hook);
	private static string GameCaption(string title)
	{
		int num = title.IndexOf('|');
		string text = ((num < 0) ? title : title.Substring(0, num)).Trim();
		if (!text.Equals("Kyze", StringComparison.OrdinalIgnoreCase) && !text.Equals("Kyze Launcher", StringComparison.OrdinalIgnoreCase) && !text.Equals("KyzeLauncher", StringComparison.OrdinalIgnoreCase) && !text.Equals("KYZE-LAUNCHER", StringComparison.OrdinalIgnoreCase) && !text.Equals("KYZE", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		return "KyzeLauncher";
	}
	private void BeginBranding()
	{
		try
		{
			if (this.smallIcon == null)
			{
				this.iconBytes = new MemoryStream(Kyze.Resource("icon"));
				this.largeIcon = new Icon(this.iconBytes, 32, 32);
				this.iconBytes.Position = 0L;
				this.smallIcon = new Icon(this.iconBytes, 16, 16);
			}
			this.nextTry = DateTime.MinValue;
			this.nameEvent = delegate(IntPtr hook, uint code, IntPtr h, int obj, int child, uint thread, uint stamp)
			{
				if (obj == 0 && child == 0 && h != IntPtr.Zero)
				{
					this.BrandWindow(h);
				}
			};
			this.titleHook = Kyze.SetWinEventHook(32780U, 32780U, IntPtr.Zero, this.nameEvent, (uint)this.gameProc.Id, 0U, 0U);
			this.showHook = Kyze.SetWinEventHook(32770U, 32770U, IntPtr.Zero, this.nameEvent, (uint)this.gameProc.Id, 0U, 0U);
			this.FindGameCaption();
		}
		catch
		{
			this.Note("KyzeLauncher • WM_SETICON");
		}
	}
	private void FindGameCaption()
	{
		if (this.gameProc == null)
		{
			return;
		}
		if (this.branded != IntPtr.Zero && Kyze.IsWindow(this.branded) && Kyze.IsWindowVisible(this.branded))
		{
			this.BrandWindow(this.branded);
			return;
		}
		uint id = (uint)this.gameProc.Id;
		Kyze.EnumWindows(delegate(IntPtr h, IntPtr unused)
		{
			uint num;
			if (Kyze.GetWindowThreadProcessId(h, out num) != 0U && num == id && Kyze.IsWindowVisible(h))
			{
				this.BrandWindow(h);
			}
			return this.branded != h;
		}, IntPtr.Zero);
	}
	private void BrandWindow(IntPtr h)
	{
		if (this.changing || this.gameProc == null || h == IntPtr.Zero || DateTime.UtcNow < this.nextTry)
		{
			return;
		}
		this.changing = true;
		try
		{
			uint num;
			if (Kyze.GetWindowThreadProcessId(h, out num) != 0U && num == (uint)this.gameProc.Id && Kyze.IsWindowVisible(h) && this.GameLive())
			{
				StringBuilder stringBuilder = new StringBuilder(512);
				Kyze.GetWindowText(h, stringBuilder, stringBuilder.Capacity);
				string text = stringBuilder.ToString();
				string text2 = Kyze.GameCaption(text);
				if (text2 != null)
				{
					if (this.branded != h)
					{
						this.StopCaption();
						Kyze.ColorCaption(h);
					}
					else if (text != text2 && this.lastTitleWrite != DateTime.MinValue && !this.titleRewritten)
					{
						this.titleRewritten = true;
						this.WatchCaption();
						this.SyncCaption();
					}
					if (this.branded != h || DateTime.UtcNow >= this.iconCheck)
					{
						if (this.largeIcon != null && this.smallIcon != null)
						{
							IntPtr intPtr;
							Kyze.SendIcon(h, 128U, IntPtr.Zero, this.smallIcon.Handle, 2U, 40U, out intPtr);
							Kyze.SendIcon(h, 128U, new IntPtr(1), this.largeIcon.Handle, 2U, 40U, out intPtr);
						}
						this.iconCheck = DateTime.UtcNow.AddSeconds(6.0);
						this.branded = h;
					}
					if (text != text2 && (DateTime.UtcNow - this.lastTitleWrite).TotalMilliseconds >= 24.0)
					{
						this.lastTitleWrite = DateTime.UtcNow;
						IntPtr intPtr;
						if (Kyze.SendTitle(h, 12U, IntPtr.Zero, text2, 2U, 40U, out intPtr) == IntPtr.Zero)
						{
							this.nextTry = DateTime.UtcNow.AddSeconds(2.0);
						}
					}
				}
			}
		}
		catch
		{
			this.nextTry = DateTime.UtcNow.AddSeconds(2.0);
		}
		finally
		{
			this.changing = false;
		}
	}
	private void EndBranding()
	{
		if (this.titleHook != IntPtr.Zero)
		{
			Kyze.UnhookWinEvent(this.titleHook);
		}
		if (this.showHook != IntPtr.Zero)
		{
			Kyze.UnhookWinEvent(this.showHook);
		}
		this.StopCaption();
		if (this.smallIcon != null)
		{
			this.smallIcon.Dispose();
			this.smallIcon = null;
		}
		if (this.largeIcon != null)
		{
			this.largeIcon.Dispose();
			this.largeIcon = null;
		}
		if (this.iconBytes != null)
		{
			this.iconBytes.Dispose();
			this.iconBytes = null;
		}
		this.titleHook = (this.showHook = (this.branded = IntPtr.Zero));
		this.nameEvent = null;
	}
	[DllImport("gdi32.dll")]
	private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);
	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();
	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, IntPtr lParam);
	[DllImport("user32.dll")]
	private static extern int GetSystemMetrics(int nIndex);
	[DllImport("user32.dll")]
	private static extern bool IsZoomed(IntPtr hWnd);
	[StructLayout(LayoutKind.Sequential)]
	private struct MARGINS
	{
		public int Left;
		public int Right;
		public int Top;
		public int Bottom;
	}
	[DllImport("dwmapi.dll")]
	private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Kyze.MARGINS margins);
	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int length);
	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();
	[DllImport("user32.dll")]
	private static extern bool ClientToScreen(IntPtr h, ref Point location);
	[DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
	private static extern int ReadGameStyle(IntPtr hwnd, int index);
	[DllImport("user32.dll")]
	private static extern bool GetTitleBarInfo(IntPtr hwnd, ref Kyze.CaptionInfo info);
	private static void ColorCaption(IntPtr handle)
	{
		if (handle == IntPtr.Zero || SystemInformation.HighContrast)
		{
			return;
		}
		try
		{
			int dark = 1;
			if (Kyze.DwmSetWindowAttribute(handle, 20, ref dark, 4) != 0)
			{
				Kyze.DwmSetWindowAttribute(handle, 19, ref dark, 4);
			}
			int corner = 2;
			Kyze.DwmSetWindowAttribute(handle, 33, ref corner, 4);
			int border = ColorTranslator.ToWin32(Color.FromArgb(92, 52, 145));
			Kyze.DwmSetWindowAttribute(handle, 34, ref border, 4);
			int num = ColorTranslator.ToWin32(Kyze.TitleSurface);
			int num2 = ColorTranslator.ToWin32(Kyze.TitleInk);
			if (Kyze.DwmSetWindowAttribute(handle, 35, ref num, 4) == 0)
			{
				Kyze.DwmSetWindowAttribute(handle, 36, ref num2, 4);
			}
		}
		catch (EntryPointNotFoundException)
		{
		}
		catch (DllNotFoundException)
		{
		}
	}
	private void WatchCaption()
	{
		if (this.captionTimer != null)
		{
			return;
		}
		this.captionTimer = new System.Windows.Forms.Timer
		{
			Interval = 32
		};
		this.captionTimer.Tick += delegate(object param0, EventArgs param1)
		{
			this.SyncCaption();
		};
		this.captionTimer.Start();
	}
	private static Rectangle TextBounds(int start, int end, int top, int bottom, int clientTop, int iconWidth, int buttonWidth)
	{
		int num = Math.Min(bottom, clientTop) - top;
		int num2 = end - Math.Max(6 * num, buttonWidth * 3 + 8);
		if (num < 13 || num > 96 || num2 - start < 100 || bottom > clientTop + 3)
		{
			return Rectangle.Empty;
		}
		return new Rectangle(start, top, num2 - start, num);
	}
	private bool CaptionArea(IntPtr hwnd, out Rectangle area)
	{
		area = Rectangle.Empty;
		uint num;
		if (!this.titleRewritten || hwnd == IntPtr.Zero || this.gameProc == null || Kyze.GetForegroundWindow() != hwnd || !Kyze.IsWindowVisible(hwnd) || Kyze.IsIconic(hwnd) || SystemInformation.HighContrast || Kyze.GetWindowThreadProcessId(hwnd, out num) == 0U || num != (uint)this.gameProc.Id)
		{
			return false;
		}
		if ((Kyze.ReadGameStyle(hwnd, -16) & 12582912) != 12582912)
		{
			return false;
		}
		Kyze.CaptionInfo captionInfo = new Kyze.CaptionInfo
		{
			size = Marshal.SizeOf(typeof(Kyze.CaptionInfo))
		};
		Point point = default(Point);
		if (!Kyze.GetTitleBarInfo(hwnd, ref captionInfo) || (captionInfo.bar & 32768U) != 0U || !Kyze.ClientToScreen(hwnd, ref point))
		{
			return false;
		}
		area = Kyze.TextBounds(point.X, captionInfo.right, captionInfo.top, captionInfo.bottom, point.Y, SystemInformation.SmallIconSize.Width, SystemInformation.CaptionButtonSize.Width);
		return !area.IsEmpty;
	}
	private void SyncCaption()
	{
		try
		{
			Rectangle rectangle;
			if (!this.CaptionArea(this.branded, out rectangle))
			{
				if (this.fixedCaption != null && !this.fixedCaption.IsDisposed && this.fixedCaption.Visible)
				{
					this.fixedCaption.Hide();
				}
			}
			else
			{
				if (this.fixedCaption == null || this.fixedCaption.IsDisposed)
				{
					this.fixedCaption = new Kyze.StableCaption
					{
						Mark = this.smallIcon
					};
				}
				if (this.fixedCaption.Bounds != rectangle)
				{
					this.fixedCaption.Bounds = rectangle;
				}
				if (!this.fixedCaption.Visible)
				{
					this.fixedCaption.Show(new Kyze.CaptionOwner(this.branded));
				}
			}
		}
		catch
		{
			this.DropCaption();
		}
	}
	private void DropCaption()
	{
		if (this.fixedCaption != null)
		{
			this.fixedCaption.Dispose();
			this.fixedCaption = null;
		}
	}
	private void StopCaption()
	{
		if (this.captionTimer != null)
		{
			this.captionTimer.Stop();
			this.captionTimer.Dispose();
			this.captionTimer = null;
		}
		this.DropCaption();
		this.titleRewritten = false;
		this.lastTitleWrite = DateTime.MinValue;
	}
	private void Open()
	{
		this.opened = (this.lastPing = DateTime.UtcNow);
		this.shell = new Kyze.ShellForm
		{
			Text = "KyzeLauncher",
			Icon = this.tray.Icon,
			BackColor = Kyze.TitleSurface,
			AutoScaleMode = AutoScaleMode.None,
			StartPosition = FormStartPosition.Manual
		};
		this.TrackShell();
		this.shell.FormClosing += delegate(object sender, FormClosingEventArgs ev)
		{
			if (this.quitting)
			{
				return;
			}
			ev.Cancel = true;
			if (this.fileWork)
			{
				return;
			}
			if (this.Busy)
			{
				this.HideView();
				return;
			}
			this.ui.BeginInvoke(new Action(this.Quit));
		};
		this.shell.Shown += async delegate(object param0, EventArgs param1)
		{
			try
			{
				WebView2 view = new WebView2
				{
					Dock = DockStyle.Fill,
					DefaultBackgroundColor = Kyze.TitleSurface
				};
				this.shell.Controls.Add(view);
				CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Kyze.Store, "WebView2"), null);
				if (!this.quitting)
				{
					await view.EnsureCoreWebView2Async(env);
					if (!this.quitting)
					{
						view.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
						view.CoreWebView2.Settings.AreDevToolsEnabled = false;
						view.CoreWebView2.Settings.IsStatusBarEnabled = false;
						view.CoreWebView2.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs e)
						{
							Uri uri;
							if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out uri) || uri.GetLeftPart(UriPartial.Authority) != this.origin)
							{
								e.Cancel = true;
							}
						};
						view.CoreWebView2.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs e)
						{
							e.Handled = true;
						};
						view.CoreWebView2.Navigate(this.origin + "/#" + Kyze.Key);
					}
				}
			}
			catch (Exception ex)
			{
				if (!this.quitting)
				{
					string str = this.NativeText(new string[]
					{
						"Não foi possível abrir a interface. Abrir a página da Microsoft para verificar o WebView2 Runtime?",
						"WebView2 failed. Open Microsoft page?",
						"No se pudo iniciar la interfaz. ¿Abrir la página de Microsoft para comprobar WebView2 Runtime?",
						"无法启动界面。是否打开 Microsoft 的 WebView2 运行时页面？",
						"Не удалось открыть интерфейс. Перейти на страницу WebView2 Runtime на сайте Microsoft?",
						"Arayüz açılamadı. Microsoft WebView2 Runtime sayfası açılsın mı?"
					});
					if (MessageBox.Show(str + "\r\n" + ex.Message + "\r\nhttps://developer.microsoft.com/microsoft-edge/webview2/", "KyzeLauncher", MessageBoxButtons.OKCancel) == DialogResult.OK)
					{
						try
						{
							Process.Start("https://developer.microsoft.com/microsoft-edge/webview2/");
						}
						catch
						{
						}
					}
					this.ui.BeginInvoke(new Action(this.Quit));
				}
			}
		};
		this.shell.HandleCreated += delegate
		{
			Kyze.ColorCaption(this.shell.Handle);
		};
		this.shell.Show();
		this.window = this.shell.Handle;
		Kyze.ColorCaption(this.window);
		this.FitShell();
	}
	private void CloseSplash()
	{
		if (this.splashTimer != null)
		{
			this.splashTimer.Stop();
			this.splashTimer.Dispose();
			this.splashTimer = null;
		}
		if (this.splash != null)
		{
			this.splash.Dispose();
			this.splash = null;
		}
	}
	private void ShowSplash()
	{
		this.CloseSplash();
		Kyze.LaunchCard launchCard = new Kyze.LaunchCard
		{
			FormBorderStyle = FormBorderStyle.None,
			StartPosition = FormStartPosition.Manual,
			AutoScaleMode = AutoScaleMode.None,
			ClientSize = new Size(420, 134),
			ShowInTaskbar = false,
			BackColor = Kyze.TitleSurface,
			player = (string.IsNullOrWhiteSpace(this.prefs.name) ? this.NativeText(new string[]
			{
				"Jogador",
				"Player",
				"Jugador",
				"玩家",
				"Игрок",
				"Oyuncu"
			}) : this.prefs.name),
			status = this.NativeText(new string[]
			{
				"Iniciando o jogo…",
				"Starting game…",
				"Iniciando el juego…",
				"游戏启动中…",
				"Запуск игры…",
				"Oyun başlatılıyor…"
			})
		};
		launchCard.Bounds = Kyze.FitArea(this.ShellArea(), launchCard.Bounds, true);
		launchCard.Text = "KyzeLauncher";
		launchCard.Icon = this.tray.Icon;
		this.splash = launchCard;
		try
		{
			using (MemoryStream memoryStream = new MemoryStream(Convert.FromBase64String(this.prefs.photo.Split(new char[]
			{
				','
			})[1])))
			{
				using (Image image = Image.FromStream(memoryStream))
				{
					launchCard.avatar = new Bitmap(image);
				}
			}
		}
		catch
		{
			launchCard.avatar = this.tray.Icon.ToBitmap();
		}
		launchCard.Show();
		launchCard.BringToFront();
		this.splashTimer = new System.Windows.Forms.Timer
		{
			Interval = 3000
		};
		this.splashTimer.Tick += delegate(object param0, EventArgs param1)
		{
			this.CloseSplash();
		};
		this.splashTimer.Start();
	}
	private static Rectangle FitArea(Rectangle area, Rectangle desired, bool center)
	{
		int num = Math.Min(area.Width, desired.Width);
		int num2 = Math.Min(area.Height, desired.Height);
		int x = center ? (area.Left + (area.Width - num) / 2) : Math.Max(area.Left, Math.Min(area.Right - num, desired.Left));
		int y = center ? (area.Top + (area.Height - num2) / 2) : Math.Max(area.Top, Math.Min(area.Bottom - num2, desired.Top));
		return new Rectangle(x, y, num, num2);
	}
	private Rectangle ShellArea()
	{
		if (this.shell == null || this.shell.IsDisposed || this.shell.WindowState == FormWindowState.Minimized)
		{
			return Screen.FromPoint(Cursor.Position).WorkingArea;
		}
		return Screen.FromControl(this.shell).WorkingArea;
	}
	private void FitShell()
	{
		if (this.fitting || this.quitting || this.shell == null || this.shell.IsDisposed || this.shell.WindowState != FormWindowState.Normal)
		{
			return;
		}
		this.fitting = true;
		try
		{
			Rectangle area = this.ShellArea();
			this.shell.MinimumSize = new Size(Math.Min(540, area.Width), Math.Min(410, area.Height));
			Rectangle rectangle = Kyze.FitArea(area, this.shell.Bounds, false);
			if (this.shell.Bounds != rectangle)
			{
				this.shell.Bounds = rectangle;
			}
		}
		finally
		{
			this.fitting = false;
		}
	}
	private void DisplayChanged(object sender, EventArgs e)
	{
		if (this.quitting || this.shell == null || !this.shell.IsHandleCreated)
		{
			return;
		}
		try
		{
			this.shell.BeginInvoke(new Action(this.FitShell));
		}
		catch (InvalidOperationException)
		{
		}
	}
	private void TrackShell()
	{
		Rectangle workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
		this.shell.Bounds = Kyze.FitArea(workingArea, new Rectangle(0, 0, 1480, 910), true);
		this.shell.ResizeEnd += delegate(object param0, EventArgs param1)
		{
			this.FitShell();
		};
		this.shell.DpiChanged += delegate(object param0, DpiChangedEventArgs param1)
		{
			this.DisplayChanged(null, EventArgs.Empty);
		};
		System.Windows.Forms.Timer settle = new System.Windows.Forms.Timer
		{
			Interval = 220
		};
		settle.Tick += delegate(object param0, EventArgs param1)
		{
			if (Control.MouseButtons != MouseButtons.None)
			{
				return;
			}
			settle.Stop();
			this.FitShell();
		};
		EventHandler value = delegate(object param0, EventArgs param1)
		{
			if (!this.fitting && !this.quitting)
			{
				settle.Stop();
				settle.Start();
			}
		};
		this.shell.LocationChanged += value;
		this.shell.SizeChanged += value;
		this.shell.SizeChanged += delegate
		{
			foreach (Control c in this.shell.Controls)
			{
				WebView2 wv = c as WebView2;
				if (wv != null && wv.CoreWebView2 != null)
				{
					wv.CoreWebView2.ExecuteScriptAsync(this.shell.WindowState == FormWindowState.Maximized ? "document.body.classList.add('maximized')" : "document.body.classList.remove('maximized')");
				}
			}
		};
		SystemEvents.DisplaySettingsChanged += this.DisplayChanged;
		this.shell.Disposed += delegate(object param0, EventArgs param1)
		{
			SystemEvents.DisplaySettingsChanged -= this.DisplayChanged;
			settle.Dispose();
		};
	}
	private static void TestMonitorArea()
	{
		foreach (Rectangle area in new Rectangle[]
		{
			new Rectangle(-1080, -400, 1080, 1880),
			new Rectangle(20, 20, 720, 1200),
			new Rectangle(1920, 100, 768, 984),
			new Rectangle(0, 0, 1280, 672),
			new Rectangle(0, -1080, 1920, 1040)
		})
		{
			bool[] array2 = new bool[2];
			array2[0] = true;
			foreach (bool center in array2)
			{
				Rectangle rect = Kyze.FitArea(area, new Rectangle(2500, 800, 1480, 910), center);
				if (!area.Contains(rect) || rect.Width != Math.Min(1480, area.Width) || rect.Height != Math.Min(910, area.Height))
				{
					throw new Exception("Monitor");
				}
			}
		}
	}
	private static string EngineBindings(string root)
	{
		return Path.Combine(root, "engine", "bindings.ini");
	}
	private static string LogNumber(string line)
	{
		Match match = Regex.Match(line, "\\bsensitivity=([0-9.eE+-]+)");
		double num;
		if (!match.Success || !double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out num))
		{
			return "";
		}
		return num.ToString("G7", CultureInfo.InvariantCulture);
	}
	private static Kyze.InputRecord InspectLog(string log, string expected)
	{
		Kyze.InputRecord inputRecord = new Kyze.InputRecord();
		bool flag = false;
		foreach (string text in log.Split(new char[]
		{
			'\n'
		}))
		{
			if (text.Contains("mouse and keyboard: on, as bindings.ini"))
			{
				Match match = Regex.Match(text, "\\bfile=\"?(.+?\\\\bindings\\.ini)\"?(?=\\s|$)", RegexOptions.IgnoreCase);
				inputRecord.path = (match.Success ? match.Groups[1].Value : "");
				inputRecord.stamp = Regex.Match(text, "\\d{4}-\\d\\d-\\d\\d \\d\\d:\\d\\d:\\d\\d").Value;
				inputRecord.movement = Kyze.LogNumber(text);
				inputRecord.status = ((!match.Success) ? "unknown" : (Kyze.PathsEqual.Equals(inputRecord.path, expected) ? "match" : "other"));
			}
			else if (text.Contains("mouse and keyboard: off"))
			{
				inputRecord.status = "off";
				inputRecord.path = (inputRecord.movement = (inputRecord.aim = ""));
			}
			else if (text.Contains("mouse aiming:") && text.Contains("sensitivity="))
			{
				inputRecord.aim = Kyze.LogNumber(text);
			}
			if (text.Contains("bindings.ini: ignoring") || text.Contains("bindings.ini has no actions") || text.Contains("keeping previous keyboard and mouse bindings") || text.Contains("bindings.ini: using the first key"))
			{
				flag = true;
			}
		}
		if (flag && inputRecord.status == "match")
		{
			inputRecord.status = "partial";
		}
		return inputRecord;
	}
	private static Kyze.InputRecord InputEvidence(string root, string expected)
	{
		Kyze.InputRecord result;
		try
		{
			string text = Path.Combine(root, "logs");
			string text2 = Path.Combine(text, "play.log.err");
			string path = File.Exists(text2) ? text2 : Path.Combine(text, "play.log");
			if (!File.Exists(path))
			{
				result = null;
			}
			else
			{
				Kyze.NoLink(text);
				Kyze.NoLink(path);
				using (FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Write | FileShare.Delete))
				{
					using (StreamReader streamReader = new StreamReader(fileStream, Encoding.UTF8, true))
					{
						char[] array = new char[524288];
						int length = streamReader.ReadBlock(array, 0, array.Length);
						Kyze.InputRecord inputRecord = Kyze.InspectLog(new string(array, 0, length), expected);
						if (inputRecord.status == "match")
						{
							DateTime dateTime;
							if (!File.Exists(expected))
							{
								inputRecord.status = "unknown";
							}
							else if (DateTime.TryParseExact(inputRecord.stamp, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dateTime) && File.GetLastWriteTime(expected) >= dateTime.AddSeconds(1.0))
							{
								inputRecord.status = "pending";
							}
						}
						result = inputRecord;
					}
				}
			}
		}
		catch (IOException)
		{
			result = null;
		}
		catch (UnauthorizedAccessException)
		{
			result = null;
		}
		return result;
	}
	private static void TestBindings()
	{
		string text = Path.Combine(Path.GetTempPath(), "Kyze bindings " + Guid.NewGuid().ToString("N"));
		string text2 = Kyze.EngineBindings(text);
		Directory.CreateDirectory(Path.GetDirectoryName(text2));
		try
		{
			string text3 = "# keep\r\nSensitivity = 0.135  ; keep\r\nMoveUp = W\r\nFuture = on\r\n";
			Kyze.Atomic(text2, text3, null, true);
			Kyze.Command command = new Kyze.Command
			{
				yes = true,
				revision = Kyze.Digest(text2 + "\0" + text3),
				changes = new Dictionary<string, string>
				{
					{
						"MoveUp",
						"Y"
					},
					{
						"Sensitivity",
						"0.14"
					},
					{
						"RT",
						"Mouse5"
					},
					{
						"InvertY",
						"1"
					}
				}
			};
			Kyze.StoreBindings(text2, command);
			bool flag;
			string text4 = Kyze.Ini(text2, out flag);
			if (!flag || !text4.Contains("0.14  ; keep") || !text4.Contains("MoveUp = Y") || !text4.Contains("RT = Mouse5") || !text4.Contains("Future = on") || !text4.Contains("InvertY = 1") || File.ReadAllText(Directory.GetFiles(Path.GetDirectoryName(text2), "bindings.ini.kyze-*.bak")[0]) != text3)
			{
				throw new Exception("bindings.ini backup");
			}
			try
			{
				Kyze.StoreBindings(text2, command);
				throw new Exception("bindings.ini revision");
			}
			catch (Exception ex)
			{
				if (ex.Message != "STALE")
				{
					throw;
				}
			}
			string text5 = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  INFO mouse and keyboard: on, as bindings.ini binds them file=" + text2 + " buttons=19 sensitivity=0.13500000536441803 sprint=TapA\r\nmouse aiming: 1:1 sensitivity=0.001500000013038516 invert_y=false";
			string text6 = Path.Combine(text, "logs");
			Directory.CreateDirectory(text6);
			File.WriteAllText(Path.Combine(text6, "play.log.err"), text5);
			Kyze.InputRecord inputRecord = Kyze.InputEvidence(text, text2);
			if (inputRecord == null || inputRecord.status != "match" || inputRecord.aim != "0.0015" || inputRecord.movement != "0.135" || Kyze.InspectLog(text5, text2 + "x").status != "other" || Kyze.InspectLog("mouse and keyboard: off (Enabled = 0)", text2).status != "off" || Kyze.InspectLog(text5 + "\nbindings.ini: ignoring unknown key", text2).status != "partial")
			{
				throw new Exception("bindings.ini log");
			}
			File.Delete(text2);
			command.revision = Kyze.Digest(text2 + "\0");
			Kyze.StoreBindings(text2, command);
			if (Kyze.Parse(Kyze.Ini(text2, out flag))["moveup"] != "Y")
			{
				throw new Exception("bindings.ini create");
			}
		}
		finally
		{
			Directory.Delete(text, true);
		}
	}
	private static string LauncherFolder()
	{
		DirectoryInfo directoryInfo = new DirectoryInfo(Application.StartupPath);
		if (directoryInfo.Parent != null && Kyze.PathsEqual.Equals(directoryInfo.Name, "Componentes") && File.Exists(Path.Combine(directoryInfo.FullName, "Compilar.cmd")))
		{
			return directoryInfo.Parent.FullName;
		}
		return directoryInfo.FullName;
	}
	private static string EditionFile(string extras)
	{
		if (!Directory.Exists(extras))
		{
			return "";
		}
		Kyze.NoLink(extras);
		string text = Path.Combine(extras, "GTA VI Ultimate Edition.zip");
		if (File.Exists(text))
		{
			Kyze.NoLink(text);
			return text;
		}
		string[] array = (from x in Directory.EnumerateFiles(extras)
		where Kyze.PathsEqual.Equals(Path.GetExtension(x), ".zip") && (File.GetAttributes(x) & FileAttributes.ReparsePoint) == (FileAttributes)0
		select x).Take(2).ToArray<string>();
		if (array.Length != 1)
		{
			return "";
		}
		return array[0];
	}
	private bool ShowEdition()
	{
		string text = Path.Combine(Kyze.LauncherFolder(), "extras");
		string text2 = Kyze.EditionFile(text);
		if (text2 == "")
		{
			using (OpenFileDialog openFileDialog = new OpenFileDialog
			{
				Title = "GTA VI Ultimate Edition",
				Filter = "ZIP|*.zip",
				InitialDirectory = (Directory.Exists(text) ? text : Kyze.LauncherFolder()),
				CheckFileExists = true,
				RestoreDirectory = true,
				Multiselect = false
			})
			{
				if (this.SelectDialog(openFileDialog) != DialogResult.OK)
				{
					return false;
				}
				text2 = Kyze.Local(openFileDialog.FileName);
			}
		}
		if (!Kyze.PathsEqual.Equals(Path.GetExtension(text2), ".zip") || !File.Exists(text2))
		{
			throw new IOException("MOD_ZIP");
		}
		Kyze.NoLink(text2);
		IntPtr h = this.LowerLauncher();
		bool result;
		try
		{
			string fileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
			Process.Start(new ProcessStartInfo(fileName, "/select,\"" + text2 + "\"")
			{
				UseShellExecute = true
			});
			this.FocusDirectory(Path.GetDirectoryName(text2), ++this.folderRequest);
			this.Note("✓ GTA VI Ultimate Edition • ZIP");
			result = true;
		}
		catch
		{
			this.ReturnToLauncher(h);
			throw;
		}
		return result;
	}
	private object ReadMods(string dir, Kyze.Command r)
	{
		object result;
		lock (this.inventoryLock)
		{
			int page;
			bool flag2 = int.TryParse(r.value, NumberStyles.None, CultureInfo.InvariantCulture, out page);
			if (!flag2 || this.modIndex == null || !Kyze.PathsEqual.Equals(dir, this.modIndex.path))
			{
				this.modIndex = Kyze.ModInventory.Scan(dir);
			}
			if (r.source != null && r.source.Length > 256)
			{
				throw new Exception("PATH");
			}
			result = this.modIndex.Page(page, r.source);
		}
		return result;
	}
	private static void TestMods()
	{
		string text = Path.Combine(Path.GetTempPath(), "KyzeMods-" + Guid.NewGuid().ToString("N"));
		try
		{
			string text2 = Path.Combine(text, "extras");
			Directory.CreateDirectory(text2);
			string text3 = Path.Combine(text2, "GTA VI Ultimate Edition.zip");
			string text4 = Path.Combine(text2, "Edition 2.0.ZIP");
			if (Kyze.EditionFile(text2) != "")
			{
				throw new Exception("ZIP absent");
			}
			File.WriteAllText(text3, "sample");
			if (!Kyze.PathsEqual.Equals(Kyze.EditionFile(text2), text3))
			{
				throw new Exception("ZIP name");
			}
			File.AppendAllText(text3, "changed");
			if (!Kyze.PathsEqual.Equals(Kyze.EditionFile(text2), text3))
			{
				throw new Exception("ZIP updated");
			}
			File.Move(text3, text4);
			if (!Kyze.PathsEqual.Equals(Kyze.EditionFile(text2), text4))
			{
				throw new Exception("ZIP renamed");
			}
			File.WriteAllText(Path.Combine(text2, "other.zip"), "test");
			if (Kyze.EditionFile(text2) != "")
			{
				throw new Exception("ZIP ambiguous");
			}
			File.WriteAllText(text3, "preferred");
			if (!Kyze.PathsEqual.Equals(Kyze.EditionFile(text2), text3))
			{
				throw new Exception("ZIP preference");
			}
			Directory.Delete(text2, true);
			DirectoryInfo directoryInfo = Directory.CreateDirectory(Path.Combine(text, "Folder", "中文"));
			Directory.CreateDirectory(Path.Combine(text, "Empty"));
			File.WriteAllText(Path.Combine(directoryInfo.FullName, "á & mod.ini"), "abc");
			for (int i = 0; i < 53; i++)
			{
				File.WriteAllText(Path.Combine(text, "file" + i + ".txt"), "");
			}
			Kyze.ModInventory modInventory = Kyze.ModInventory.Scan(text);
			if (modInventory.files != 54 || modInventory.all.Count != 57 || modInventory.skipped != 0 || modInventory.size != 3L || !Kyze.Json().Serialize(modInventory.Page(1, "")).Contains("\"page\":1") || !Kyze.Json().Serialize(modInventory.Page(0, "MOD.INI")).Contains("\"matches\":1"))
			{
				throw new Exception("Mods");
			}
		}
		finally
		{
			if (Directory.Exists(text))
			{
				Directory.Delete(text, true);
			}
		}
	}
	private readonly object prepLock = new object();
	private Process prepProc;
	private string prepStatus = "idle";
	private string prepPhase = "scanning";
	private string prepMode = "";
	private string prepLine = "";
	private int prepFiles;
	private int prepDone;
	private int prepTotal;
	private DateTime prepStart = DateTime.MinValue;
	private DateTime prepPhaseStart = DateTime.MinValue;
	private DateTime prepEnd = DateTime.MinValue;
	private const string Endpoint = "https://presence.zyron.site/v1/online";
	private const string SettingsPath = "data\\7952987A\\settings.ini";
	private const string SavePath = "data\\7952987A\\saves";
	private const string EditionZip = "GTA VI Ultimate Edition.zip";
	private static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KyzeLauncher");
	private static readonly string Store = Path.Combine(Kyze.Home, "Beta1");
	private static readonly string Key = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
	private readonly Control ui = new Control();
	private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
	private readonly NotifyIcon tray = new NotifyIcon();
	private readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer
	{
		Interval = 1000
	};
	private string origin;
	private volatile bool quitting;
	private DateTime opened;
	private DateTime lastPing;
	private bool connected;
	private bool hidden;
	private IntPtr window;
	private int listenerPort;
	private Kyze.Preferences prefs = new Kyze.Preferences();
	private string warning = "";
	private readonly List<string> notes = new List<string>();
	private Process script;
	private Process gameProc;
	private System.Windows.Forms.Timer startupProbe;
	private DateTime launchTime;
	private Stopwatch duration = new Stopwatch();
	private double initial;
	private double lastSave;
	private string lastResult = "";
	private DateTime nextPresence;
	private string session = "";
	private volatile int activeCount = -1;
	private int epoch;
	private Task queue = Task.FromResult<int>(0);
	private static readonly Regex Entry = new Regex("(?m)^([ \\t]*([A-Za-z0-9_]+)[ \\t]*=[ \\t]*)([^;#\\r\\n]*?)([ \\t]*(?:[;#][^\\r\\n]*)?)(?=\\r?$)");
	private static readonly string[] LaunchKeys = new string[]
	{
		"frame_rate",
		"stream_budget"
	};
	private static readonly string[] Picture = new string[]
	{
		"draw_scale",
		"traffic_density",
		"crowd_density",
		"gamma",
		"texture_detail",
		"reflex",
		"display_mode",
		"hdr",
		"ray_reconstruction",
		"upscaler_sharpener",
		"upscaler_sharpening",
		"depth_of_field",
		"vignette",
		"aim_vignette",
		"first_person",
		"scaling_mode",
		"motion_blur_scale",
		"dark_edges",
		"heat_haze",
		"frame_warp",
		"nvapi_cvv",
		"sync_interval"
	};
	private static readonly string[] Other = new string[]
	{
		"texture_streaming_quality",
		"vrs_enabled",
		"decoration_resolution_shift",
		"water_reflection_res_x",
		"water_reflection_res_y",
		"water_reflection_ssr",
		"tessellation",
		"tessellation_enabled",
		"directional_screen_space_shadow_quality",
		"tex_lod_scale_global",
		"hair_simulation_quality",
		"hair_gpu_memory_budget",
		"lens_flares_screen_res_div_exponent",
		"map_msaa",
		"texture_upgrades_a_frame",
		"object_detail_distance",
		"people_texture_limit",
		"people_props_texture_limit",
		"sharpen_intensity",
		"tex_lod_scale_mat_low",
		"tex_lod_scale_objects",
		"tex_lod_scale_hd",
		"tex_lod_scale_lod",
		"tex_lod_scale_slod1",
		"tex_lod_scale_slod2",
		"tex_lod_scale_slod3",
		"tex_lod_scale_slod4",
		"ped_prop_max_texture_quality",
		"ped_max_texture_quality",
		"vehicle_max_texture_quality",
		"pom_quality",
		"fur_display_quality",
		"deepsurface_quality",
		"alpha_transmission",
		"water_surface_wave_sim_quality",
		"max_tex_upgrades_per_frame",
		"lod_scale",
		"grass_lod",
		"small_cull_threshold",
		"tree_quality",
		"imposter_quality",
		"vehicle_hd_count",
		"shadow_grass_shadows",
		"shadow_particle_shadows",
		"shadow_long_shadows",
		"shadow_soft_shadows",
		"directional_shadow_quality",
		"local_shadow_quality",
		"global_illumination_quality",
		"lighting_quality",
		"reflection_quality",
		"mirror_quality",
		"volumetrics_quality",
		"volumetrics_lighting_quality",
		"water_quality",
		"water_lighting_quality",
		"water_simulation_quality",
		"subsurface_scatter_quality",
		"particle_quality",
		"decal_quality",
		"rt_lod_light_shadows",
		"rt_dynamic_shadows",
		"ssro_sample_count",
		"tex_lod_scale_mat_med",
		"tex_lod_scale_mat_high",
		"tex_lod_scale_buildings",
		"tex_lod_scale_orphan_hd",
		"shadow_alpha_shadow_quality",
		"shadow_alpha_tinted_shadows",
		"tree_tessellation_enabled",
		"vehicle_lod_bias",
		"water_tessellation_quality",
		"weapon_max_texture_quality",
		"world_height_shadow_quality",
		"timecycle_quality",
		"manual_mip_bias",
		"volumetrics_raymarch_resolution_unclamped",
		"damage_models_enabled",
		"async_compute_enabled",
		"desired_fps"
	};
	private volatile Dictionary<string, string> hw;
	private volatile bool reading;
	private static object diskSnapshot;
	private static string diskKey;
	private static DateTime diskExpires;
	private static readonly object diskLock = new object();
	private Kyze.Release latest;
	private string rpcState = "idle";
	private DateTime nextCheck;
	private DateTime nextRpc;
	private bool checking;
	private bool inRpc;
	private NamedPipeClientStream rpc;
	private static readonly string[] RootKeys = "resolution upscaler upscaler_mode frame_generation frame_generator taa motion_blur motion_blur_limit texture_quality rt_directional_shadows rt_local_shadows bvh_quality".Split(new char[]
	{
		' '
	});
	private int folderRequest;
	private static DateTime listExpires;
	private static Kyze.Release[] releaseList;
	private static readonly object listLock = new object();
	private volatile bool fileWork;
	private readonly HashSet<string> selectedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static readonly StringComparer PathsEqual = StringComparer.OrdinalIgnoreCase;
	private Kyze.NameEvent nameEvent;
	private IntPtr titleHook;
	private IntPtr showHook;
	private IntPtr branded;
	private Icon smallIcon;
	private Icon largeIcon;
	private MemoryStream iconBytes;
	private bool changing;
	private DateTime nextTry;
	private DateTime iconCheck;
	private static readonly Color TitleSurface = Color.FromArgb(16, 16, 20);
	private static readonly Color TitleInk = Color.FromArgb(255, 255, 255);
	private Kyze.StableCaption fixedCaption;
	private System.Windows.Forms.Timer captionTimer;
	private bool titleRewritten;
	private DateTime lastTitleWrite;
	private Form shell;
	private Form splash;
	private System.Windows.Forms.Timer splashTimer;
	private bool fitting;
	private readonly object inventoryLock = new object();
	private Kyze.ModInventory modIndex;

	private delegate bool EnumProc(IntPtr h, IntPtr p);
	public class Preferences
	{
		public string root = "";
		public string game = "";
		public string name = "";
		public string photo = "";
		public string lang = "en";
		public string minimize = "ask";
		public bool accepted;
		public bool participate;
		public bool intro;
		public bool imported;
		public double seconds;
		public string gpuId = "";
		public string bindings = "";
		public string[] roots = new string[0];
		public bool collapsed;
		public bool confirm = true;
		public bool notify;
		public bool discord;
		public bool showLogs = true;
	}
	public class Command
	{
		public string action;
		public string key;
		public string value;
		public string game;
		public string revision;
		public string source;
		public string destination;
		public bool yes;
		public Dictionary<string, string> changes;
	}
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct AdapterDesc
	{
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string name;
		public uint vendor;
		public uint device;
		public uint subsystem;
		public uint revision;
		public UIntPtr dedicatedVideo;
		public UIntPtr dedicatedSystem;
		public UIntPtr sharedSystem;
		public long luid;
		public uint flags;
	}

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int EnumByPreference(IntPtr factory, uint index, uint preference, ref Guid iid, out IntPtr adapter);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int GetDesc1(IntPtr adapter, out Kyze.AdapterDesc info);
	private class Card
	{
		public string name;
		public string driver;
		public string id;
		public string pnp;
		public long bytes;
		public int rank = 1000;
	}
	public class Release
	{
		public string tag_name = "";
		public string body = "";
		public string published_at = "";
	}

	private delegate void NameEvent(IntPtr hook, uint code, IntPtr window, int obj, int child, uint thread, uint time);
	private struct CaptionInfo
	{
		public int size;
		public int left;
		public int top;
		public int right;
		public int bottom;
		public uint bar;
		public uint unused;
		public uint minimize;
		public uint maximize;
		public uint help;
		public uint close;
	}
	private sealed class CaptionOwner : IWin32Window
	{

		public IntPtr Handle { get; private set; }
		public CaptionOwner(IntPtr handle)
		{
			this.Handle = handle;
		}
	}
	[StructLayout(LayoutKind.Sequential)]
	private struct RECT
	{
		public int Left;
		public int Top;
		public int Right;
		public int Bottom;
	}
	[StructLayout(LayoutKind.Sequential)]
	private struct NCCALCSIZE_PARAMS
	{
		public Kyze.RECT rgrc0;
		public Kyze.RECT rgrc1;
		public Kyze.RECT rgrc2;
		public IntPtr lppos;
	}
	private sealed class ShellForm : Form
	{
		public ShellForm()
		{
			base.FormBorderStyle = FormBorderStyle.None;
			base.MaximizeBox = true;
			base.MinimizeBox = true;
		}

		protected override CreateParams CreateParams
		{
			get
			{
				CreateParams cp = base.CreateParams;
				cp.Style |= 131072 | 65536 | 524288;
				return cp;
			}
		}

		private void UpdateRoundRegion()
		{
			if (!base.IsHandleCreated || base.Width <= 0 || base.Height <= 0)
			{
				return;
			}
			Region old = base.Region;
			if (base.WindowState == FormWindowState.Maximized)
			{
				base.Region = null;
			}
			else
			{
				base.Region = Region.FromHrgn(Kyze.CreateRoundRectRgn(0, 0, base.Width + 1, base.Height + 1, 22, 22));
			}
			if (old != null)
			{
				old.Dispose();
			}
		}

		protected override void OnHandleCreated(EventArgs e)
		{
			base.OnHandleCreated(e);
			this.UpdateRoundRegion();
		}

		protected override void OnSizeChanged(EventArgs e)
		{
			base.OnSizeChanged(e);
			this.UpdateRoundRegion();
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == 36)
			{
				Rectangle wa = Screen.FromHandle(base.Handle).WorkingArea;
				Rectangle mon = Screen.FromHandle(base.Handle).Bounds;
				base.MaximizedBounds = new Rectangle(wa.X - mon.X, wa.Y - mon.Y, wa.Width, wa.Height);
			}
			base.WndProc(ref m);
			if (m.Msg == 132 && (int)m.Result == 1 && base.WindowState == FormWindowState.Normal)
			{
				Point p = base.PointToClient(new Point((int)(m.LParam.ToInt64() & 65535L), (int)((m.LParam.ToInt64() >> 16) & 65535L)));
				int b = 6;
				bool l = p.X <= b;
				bool r = p.X >= base.ClientSize.Width - b;
				bool t = p.Y <= b;
				bool bt = p.Y >= base.ClientSize.Height - b;
				if (t && l) m.Result = (IntPtr)13;
				else if (t && r) m.Result = (IntPtr)14;
				else if (bt && l) m.Result = (IntPtr)16;
				else if (bt && r) m.Result = (IntPtr)17;
				else if (l) m.Result = (IntPtr)10;
				else if (r) m.Result = (IntPtr)11;
				else if (t) m.Result = (IntPtr)12;
				else if (bt) m.Result = (IntPtr)15;
			}
		}
	}
	private sealed class StableCaption : Form
	{
		public StableCaption()
		{
			base.AutoScaleMode = AutoScaleMode.None;
			base.FormBorderStyle = FormBorderStyle.None;
			base.StartPosition = FormStartPosition.Manual;
			base.ShowInTaskbar = false;
			base.ShowIcon = false;
			this.DoubleBuffered = true;
			this.BackColor = Kyze.TitleSurface;
			this.ForeColor = Kyze.TitleInk;
			base.Opacity = 0.996;
		}

		protected override bool ShowWithoutActivation
		{
			get
			{
				return true;
			}
		}

		protected override CreateParams CreateParams
		{
			get
			{
				CreateParams createParams = base.CreateParams;
				createParams.ExStyle |= 134742176;
				return createParams;
			}
		}
		protected override void OnPaint(PaintEventArgs e)
		{
			int num = Math.Min(base.Height - 3, SystemInformation.SmallIconSize.Width);
			if (this.Mark != null)
			{
				e.Graphics.DrawIcon(this.Mark, new Rectangle(4, (base.Height - num) / 2, num, num));
			}
			TextRenderer.DrawText(e.Graphics, "KyzeLauncher", SystemFonts.CaptionFont, new Rectangle(num + 9, 0, base.Width - num - 9, base.Height), Kyze.TitleInk, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
		}
		public Icon Mark;
	}
	private sealed class LaunchCard : Form
	{

		protected override bool ShowWithoutActivation
		{
			get
			{
				return true;
			}
		}
		protected override void Dispose(bool disposing)
		{
			if (disposing && this.avatar != null)
			{
				this.avatar.Dispose();
				this.avatar = null;
			}
			base.Dispose(disposing);
		}
		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.ScaleTransform((float)base.ClientSize.Width / 420f, (float)base.ClientSize.Height / 134f);
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using (Pen pen = new Pen(Color.FromArgb(77, 44, 122)))
			{
				using (SolidBrush solidBrush = new SolidBrush(Color.FromArgb(192, 132, 252)))
				{
					using (Font font = new Font("Segoe UI", 19f, FontStyle.Bold, GraphicsUnit.Pixel))
					{
						using (Font font2 = new Font("Segoe UI", 14f, GraphicsUnit.Pixel))
						{
							graphics.DrawRectangle(pen, 0, 0, base.Width - 1, base.Height - 1);
							using (GraphicsPath graphicsPath = new GraphicsPath())
							{
								graphicsPath.AddEllipse(24, 27, 80, 80);
								graphics.SetClip(graphicsPath);
								graphics.DrawImage(this.avatar, 24, 27, 80, 80);
								graphics.ResetClip();
								graphics.DrawPath(pen, graphicsPath);
							}
							graphics.DrawString("KyzeLauncher", font, Brushes.White, 122f, 22f);
							TextRenderer.DrawText(graphics, this.player, font2, new Rectangle(120, 54, 275, 24), Kyze.TitleInk, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
							graphics.DrawString(this.status, font2, solidBrush, 122f, 83f);
						}
					}
				}
			}
		}
		public Image avatar;
		public string player;
		public string status;
	}
	private sealed class InputRecord
	{
		public string status = "unknown";
		public string path = "";
		public string movement = "";
		public string aim = "";
		public string stamp = "";
	}
	private sealed class ModItem
	{
		public string name;
		public bool folder;
		public long bytes;
	}
	private sealed class ModInventory
	{
		public void Walk(string folder)
		{
			try
			{
				Kyze.NoLink(folder);
				foreach (string text in Directory.EnumerateFileSystemEntries(folder))
				{
					try
					{
						FileAttributes attributes = File.GetAttributes(text);
						if ((attributes & FileAttributes.ReparsePoint) != (FileAttributes)0)
						{
							this.skipped++;
						}
						else
						{
							bool flag = (attributes & FileAttributes.Directory) != (FileAttributes)0;
							long num = flag ? 0L : new FileInfo(text).Length;
							this.all.Add(new Kyze.ModItem
							{
								name = text.Substring(this.path.Length + 1),
								folder = flag,
								bytes = num
							});
							if (flag)
							{
								this.Walk(text);
							}
							else
							{
								this.files++;
								this.size += num;
							}
						}
					}
					catch (UnauthorizedAccessException)
					{
						this.skipped++;
					}
					catch (IOException)
					{
						this.skipped++;
					}
				}
			}
			catch (UnauthorizedAccessException)
			{
				this.skipped++;
			}
			catch (IOException)
			{
				this.skipped++;
			}
		}
		public static Kyze.ModInventory Scan(string path)
		{
			Kyze.ModInventory modInventory = new Kyze.ModInventory
			{
				path = path,
				exists = Directory.Exists(path)
			};
			if (modInventory.exists)
			{
				modInventory.Walk(path);
			}
			modInventory.all.Sort((Kyze.ModItem a, Kyze.ModItem b) => Kyze.PathsEqual.Compare(a.name, b.name));
			return modInventory;
		}
		public object Page(int page, string query)
		{
			List<Kyze.ModItem> list = string.IsNullOrEmpty(query) ? this.all : (from x in this.all
			where x.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
			select x).ToList<Kyze.ModItem>();
			int num = Math.Max(1, (list.Count + 50 - 1) / 50);
			int num2 = Math.Min(Math.Max(0, page), num - 1);
			return new
			{
				files = this.files,
				size = this.size,
				path = this.path,
				exists = this.exists,
				skipped = this.skipped,
				folders = this.all.Count - this.files,
				matches = list.Count,
				page = num2,
				pages = num,
				items = list.Skip(num2 * 50).Take(50).ToArray<Kyze.ModItem>()
			};
		}
		public int files;
		public int skipped;
		public long size;
		public bool exists;
		public string path;
		public List<Kyze.ModItem> all = new List<Kyze.ModItem>();
	}
}
