using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HearthstoneNetworkRescue
{
	internal static class Program
	{
		[STAThread]
		private static void Main()
		{
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			Application.Run(new MainForm());
		}
	}

	internal sealed class MainForm : Form
	{
		private readonly ListView _connections = new ListView();
		private readonly Button _refreshButton = new Button();
		private readonly Button _disconnectButton = new Button();
		private readonly Label _status = new Label();
		private readonly TextBox _messages = new TextBox();
		private readonly TextBox _gameRoot = new TextBox();
		private readonly Button _browseGameRootButton = new Button();
		private readonly Button _installShimButton = new Button();
		private readonly Button _restoreShimButton = new Button();
		private readonly Button _refreshShimButton = new Button();
		private readonly Button _copyPromptButton = new Button();
		private readonly Label _shimStatus = new Label();
		private readonly Timer _autoRefreshTimer = new Timer();
		private readonly List<TcpConnectionInfo> _visibleConnections = new List<TcpConnectionInfo>();
		private bool _busy;
		private bool _updatingSelection;
		private int _detectedConnectionIndex = -1;
		private string _lastAutomaticError;

		public MainForm()
		{
			Text = "炉石网络急救工具";
			try
			{
				Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
			}
			catch
			{
			}
			StartPosition = FormStartPosition.CenterScreen;
			MinimumSize = new Size(760, 720);
			Size = new Size(820, 760);
			Font = new Font("Microsoft YaHei UI", 9F);

			var title = new Label
			{
				Text = "炉石网络急救工具",
				Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
				AutoSize = true,
				Location = new Point(20, 18)
			};

			var description = new Label
			{
				Text = "自动从炉石日志识别当前对局服务器；每次只断开一条游戏连接，不影响登录服务连接。",
				AutoSize = true,
				Location = new Point(23, 58)
			};

			_connections.Location = new Point(24, 88);
			_connections.Size = new Size(758, 245);
			_connections.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			_connections.View = View.Details;
			_connections.FullRowSelect = true;
			_connections.GridLines = true;
			_connections.CheckBoxes = false;
			_connections.MultiSelect = false;
			_connections.HideSelection = false;
			_connections.ItemSelectionChanged += delegate(object sender, ListViewItemSelectionChangedEventArgs e)
			{
				if(_busy || _updatingSelection)
					return;

				if(e.IsSelected && e.ItemIndex != _detectedConnectionIndex)
				{
					_updatingSelection = true;
					e.Item.Selected = false;
					if(_detectedConnectionIndex >= 0 && _detectedConnectionIndex < _connections.Items.Count)
						_connections.Items[_detectedConnectionIndex].Selected = true;
					_updatingSelection = false;
					_status.Text = "该连接不是日志确认的当前对局服务器，已禁止选择。";
				}

			};
			_connections.Columns.Add("进程", 120);
			_connections.Columns.Add("本地地址", 190);
			_connections.Columns.Add("远程地址", 210);
			_connections.Columns.Add("用途 / 操作", 190);

			_refreshButton.Text = "刷新连接";
			_refreshButton.Size = new Size(120, 38);
			_refreshButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
			_refreshButton.Location = new Point(24, 350);
			_refreshButton.Click += delegate
			{
				RefreshConnections(true);
			};

			_disconnectButton.Text = "断开当前对局连接";
			_disconnectButton.Size = new Size(155, 38);
			_disconnectButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
			_disconnectButton.Location = new Point(156, 350);
			_disconnectButton.BackColor = Color.FromArgb(197, 56, 56);
			_disconnectButton.ForeColor = Color.White;
			_disconnectButton.FlatStyle = FlatStyle.Flat;
			_disconnectButton.Click += delegate { DisconnectSelected(); };

			_status.AutoEllipsis = true;
			_status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			_status.Location = new Point(24, 400);
			_status.Size = new Size(758, 24);

			var messagesLabel = new Label
			{
				Text = "操作消息",
				AutoSize = true,
				Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
				Location = new Point(24, 435)
			};

			_messages.ReadOnly = true;
			_messages.Multiline = true;
			_messages.ScrollBars = ScrollBars.Vertical;
			_messages.BackColor = Color.White;
			_messages.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			_messages.Location = new Point(24, 460);
			_messages.Size = new Size(758, 82);

			var shimGroup = new GroupBox
			{
				Text = "闪退旁路补丁（实验性、可恢复）",
				Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
				Location = new Point(24, 555),
				Size = new Size(758, 140)
			};

			var shimDescription = new Label
			{
				Text = "暂时关闭炉石内置网络诊断路径；不与断线操作联动。安装和恢复时必须关闭炉石。",
				AutoEllipsis = true,
				Location = new Point(14, 22),
				Size = new Size(724, 20),
				Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
			};

			_gameRoot.Location = new Point(14, 47);
			_gameRoot.Size = new Size(548, 24);
			_gameRoot.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

			_browseGameRootButton.Text = "选择炉石目录";
			_browseGameRootButton.Location = new Point(570, 45);
			_browseGameRootButton.Size = new Size(168, 28);
			_browseGameRootButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
			_browseGameRootButton.Click += delegate { BrowseGameRoot(); };

			_installShimButton.Text = "安装旁路补丁";
			_installShimButton.Location = new Point(14, 78);
			_installShimButton.Size = new Size(130, 30);
			_installShimButton.Click += delegate { InstallShim(); };

			_restoreShimButton.Text = "恢复原 DLL";
			_restoreShimButton.Location = new Point(152, 78);
			_restoreShimButton.Size = new Size(120, 30);
			_restoreShimButton.Click += delegate { RestoreShim(); };

			_refreshShimButton.Text = "刷新状态";
			_refreshShimButton.Location = new Point(280, 78);
			_refreshShimButton.Size = new Size(100, 30);
			_refreshShimButton.Click += delegate { RefreshShimStatus(true); };

			_copyPromptButton.Text = "不信任？复制重建提示词";
			_copyPromptButton.Location = new Point(390, 78);
			_copyPromptButton.Size = new Size(190, 30);
			_copyPromptButton.Click += delegate { CopyValidationPrompt(); };

			_shimStatus.AutoEllipsis = true;
			_shimStatus.Location = new Point(14, 113);
			_shimStatus.Size = new Size(724, 20);
			_shimStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

			shimGroup.Controls.Add(shimDescription);
			shimGroup.Controls.Add(_gameRoot);
			shimGroup.Controls.Add(_browseGameRootButton);
			shimGroup.Controls.Add(_installShimButton);
			shimGroup.Controls.Add(_restoreShimButton);
			shimGroup.Controls.Add(_refreshShimButton);
			shimGroup.Controls.Add(_copyPromptButton);
			shimGroup.Controls.Add(_shimStatus);

			_autoRefreshTimer.Interval = 2000;
			_autoRefreshTimer.Tick += delegate
			{
				if(!_busy)
					RefreshConnections(false);
			};

			Controls.Add(title);
			Controls.Add(description);
			Controls.Add(_connections);
			Controls.Add(_refreshButton);
			Controls.Add(_disconnectButton);
			Controls.Add(_status);
			Controls.Add(messagesLabel);
			Controls.Add(_messages);
			Controls.Add(shimGroup);

			_gameRoot.Text = TracertShimManager.FindGameRoot() ?? string.Empty;
			RefreshShimStatus(false);

			Shown += delegate
			{
				RefreshConnections(false);
				_autoRefreshTimer.Start();
			};
			FormClosed += delegate { _autoRefreshTimer.Stop(); };
		}

		private void RefreshConnections(bool reportResult)
		{
			if(_busy)
				return;

			try
			{
				var detectedServer = GameServerDetector.TryGetCurrentGameServer();
				_visibleConnections.Clear();
				_visibleConnections.AddRange(TcpManager.FindHearthstoneGameConnections());
				_detectedConnectionIndex = -1;
				_updatingSelection = true;
				_connections.BeginUpdate();
				_connections.Items.Clear();

				for(var index = 0; index < _visibleConnections.Count; index++)
				{
					var connection = _visibleConnections[index];
					var isCurrentGame = detectedServer != null
						&& string.Equals(connection.RemoteAddress, detectedServer.Address, StringComparison.Ordinal)
						&& connection.RemotePort == detectedServer.Port;
					var item = new ListViewItem("Hearthstone (" + connection.ProcessId + ")");
					item.SubItems.Add(connection.LocalAddress + ":" + connection.LocalPort);
					item.SubItems.Add(connection.RemoteAddress + ":" + connection.RemotePort);
					item.SubItems.Add(isCurrentGame
						? "当前对局服务器（可断开）"
						: detectedServer != null
							? "登录/服务连接（禁止断开）"
							: "未识别连接（禁止断开）");
					if(isCurrentGame)
					{
						item.BackColor = Color.FromArgb(225, 245, 230);
						item.ForeColor = Color.FromArgb(20, 105, 50);
					}
					else
					{
						item.BackColor = Color.FromArgb(245, 245, 245);
						item.ForeColor = Color.FromArgb(125, 125, 125);
					}
					_connections.Items.Add(item);
					if(isCurrentGame)
						_detectedConnectionIndex = index;
				}

				if(_detectedConnectionIndex >= 0)
				{
					_connections.Items[_detectedConnectionIndex].Selected = true;
					_connections.Items[_detectedConnectionIndex].Focused = true;
					_connections.EnsureVisible(_detectedConnectionIndex);
				}
				_connections.EndUpdate();
				_updatingSelection = false;
				_disconnectButton.Enabled = true;
				var statusText = _visibleConnections.Count == 0
					? "没有发现炉石游戏连接。请确认炉石已进入游戏后再刷新。"
					: _detectedConnectionIndex >= 0
						? "已确认当前对局服务器：" + _visibleConnections[_detectedConnectionIndex].RemoteAddress + ":" + _visibleConnections[_detectedConnectionIndex].RemotePort
						: "暂未识别当前对局服务器；点击断开时会立即重新检测。";
				SetStatus(statusText, _detectedConnectionIndex >= 0 ? Color.FromArgb(20, 105, 50) : Color.FromArgb(130, 85, 0));
				_lastAutomaticError = null;
				if(reportResult)
					AppendMessage(statusText);
			}
			catch(Exception ex)
			{
				var message = "刷新失败：" + ex.Message;
				SetStatus(message, Color.FromArgb(180, 30, 30));
				if(reportResult || !string.Equals(message, _lastAutomaticError, StringComparison.Ordinal))
					AppendMessage(message);
				_lastAutomaticError = message;
				Logger.Write("Refresh failed: " + ex);
			}
		}

		private void DisconnectSelected()
		{
			if(_busy)
				return;

			TcpConnectionInfo connection;
			string resolveError;
			if(!TryResolveCurrentGameConnection(out connection, out resolveError))
			{
				RefreshConnections(false);
				SetStatus(resolveError, Color.FromArgb(180, 30, 30));
				AppendMessage(resolveError);
				return;
			}

			_busy = true;
			_autoRefreshTimer.Stop();
			_refreshButton.Enabled = false;
			_disconnectButton.Enabled = false;
			uint result;
			try
			{
				result = TcpManager.DeleteConnection(connection);
			}
			catch(Exception ex)
			{
				result = unchecked((uint)ex.HResult);
				Logger.Write("Disconnect exception: " + ex);
			}
			var succeeded = result == 0 || result == 1168;
			if(succeeded)
				Logger.Write("Disconnected current game server " + connection.RemoteAddress + ":" + connection.RemotePort + " for PID " + connection.ProcessId);
			else
				Logger.Write("Failed to disconnect " + connection.RemoteAddress + ":" + connection.RemotePort + ", error=" + result);

			_busy = false;
			_refreshButton.Enabled = true;
			_disconnectButton.Enabled = true;
			_autoRefreshTimer.Start();
			RefreshConnections(false);

			if(succeeded)
			{
				var message = "已断开当前对局连接 " + connection.RemoteAddress + ":" + connection.RemotePort + "；炉石将自动重连。";
				SetStatus(message, Color.FromArgb(20, 105, 50));
				AppendMessage(message);
			}
			else
			{
				var message = "断开失败：" + connection.RemoteAddress + ":" + connection.RemotePort + "（错误 " + result + "）。请确认已允许管理员权限。";
				SetStatus(message, Color.FromArgb(180, 30, 30));
				AppendMessage(message);
			}
		}

		private static bool TryResolveCurrentGameConnection(out TcpConnectionInfo connection, out string error)
		{
			connection = null;
			error = null;
			var detectedServer = GameServerDetector.TryGetCurrentGameServer();
			if(detectedServer == null)
			{
				error = "未从炉石日志识别到当前对局服务器。请确认炉石已启动并已进入对局。";
				return false;
			}

			var matches = TcpManager.FindHearthstoneGameConnections()
				.Where(candidate => string.Equals(candidate.RemoteAddress, detectedServer.Address, StringComparison.Ordinal)
					&& candidate.RemotePort == detectedServer.Port)
				.ToList();
			if(matches.Count == 0)
			{
				error = "日志中的当前对局服务器 " + detectedServer.Address + ":" + detectedServer.Port + " 暂无已建立连接，可能正在切换或重连，请稍后再点。";
				return false;
			}
			if(matches.Count > 1)
			{
				error = "发现多条相同的当前对局连接，为避免选错已拒绝执行。";
				return false;
			}

			connection = matches[0];
			return true;
		}

		private void SetStatus(string message, Color color)
		{
			_status.Text = message;
			_status.ForeColor = color;
		}

		private void AppendMessage(string message)
		{
			var line = DateTime.Now.ToString("HH:mm:ss") + "  " + message;
			_messages.AppendText((_messages.TextLength == 0 ? string.Empty : Environment.NewLine) + line);
			_messages.SelectionStart = _messages.TextLength;
			_messages.ScrollToCaret();
		}

		private void BrowseGameRoot()
		{
			using(var dialog = new FolderBrowserDialog
			{
				Description = "选择包含 Hearthstone.exe 的炉石安装目录",
				SelectedPath = Directory.Exists(_gameRoot.Text) ? _gameRoot.Text : string.Empty,
				ShowNewFolderButton = false
			})
			{
				if(dialog.ShowDialog(this) == DialogResult.OK)
				{
					_gameRoot.Text = dialog.SelectedPath;
					RefreshShimStatus(true);
				}
			}
		}

		private void RefreshShimStatus(bool reportResult)
		{
			var info = TracertShimManager.Inspect(_gameRoot.Text);
			_shimStatus.Text = info.Message;
			_shimStatus.ForeColor = info.State == TracertShimState.Installed
				? Color.FromArgb(20, 105, 50)
				: info.State == TracertShimState.Original
					? Color.FromArgb(40, 80, 130)
					: Color.FromArgb(180, 30, 30);
			_installShimButton.Enabled = info.State == TracertShimState.Original;
			_restoreShimButton.Enabled = info.State == TracertShimState.Installed;
			if(reportResult)
				AppendMessage(info.Message);
		}

		private void InstallShim()
		{
			try
			{
				var confirmation = TracertShimManager.GetInstallConfirmation(_gameRoot.Text);
				if(MessageBox.Show(this, confirmation, "确认安装实验性旁路补丁",
					MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
				{
					AppendMessage("已取消安装旁路补丁。");
					return;
				}
				AppendMessage(TracertShimManager.Install(_gameRoot.Text));
			}
			catch(Exception ex)
			{
				AppendMessage("旁路补丁未安装：" + ex.Message);
				Logger.Write("Install tracert shim failed: " + ex);
			}
			RefreshShimStatus(false);
		}

		private void RestoreShim()
		{
			try
			{
				var confirmation = TracertShimManager.GetRestoreConfirmation(_gameRoot.Text);
				if(MessageBox.Show(this, confirmation, "确认恢复原 DLL",
					MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
				{
					AppendMessage("已取消恢复原 DLL。");
					return;
				}
				AppendMessage(TracertShimManager.Restore(_gameRoot.Text));
			}
			catch(Exception ex)
			{
				AppendMessage("原 DLL 未恢复：" + ex.Message);
				Logger.Write("Restore tracert shim failed: " + ex);
			}
			RefreshShimStatus(false);
		}

		private void CopyValidationPrompt()
		{
			try
			{
				const string resourceName = "HearthstoneNetworkRescue.GptValidationPrompt.zh-CN.md";
				using(var stream = typeof(MainForm).Assembly.GetManifestResourceStream(resourceName))
				{
					if(stream == null)
						throw new InvalidDataException("程序中缺少本机重建提示词资源。");
					using(var reader = new StreamReader(stream))
					{
						var markdown = reader.ReadToEnd();
						var start = markdown.IndexOf("```text", StringComparison.Ordinal);
						var end = markdown.LastIndexOf("```", StringComparison.Ordinal);
						if(start < 0 || end <= start)
							throw new InvalidDataException("本机重建提示词格式不正确。");
						start += "```text".Length;
						Clipboard.SetText(markdown.Substring(start, end - start).Trim());
					}
				}
				AppendMessage("已复制本机验证与重建提示词。请粘贴给 GPT，从只读验证开始。");
			}
			catch(Exception ex)
			{
				AppendMessage("复制提示词失败：" + ex.Message);
				Logger.Write("Copy local rebuild prompt failed: " + ex);
			}
		}

	}

	internal enum TracertShimState
	{
		Missing,
		Original,
		Installed,
		Unsupported
	}

	internal sealed class TracertShimStatus
	{
		public TracertShimState State;
		public string Message;
	}

	internal static class TracertShimManager
	{
		internal const string OriginalHash = "E85B99F5F26C0532A5443F6694B7D92A00170B37D0BBAD63713B81EB8DBE8434";
		internal const string ShimHash = "1A84CE21B67CDEDF67E4C5CB305633F647759B8EA1B98FA6C5F11B157C4387C9";
		private const string ResourceName = "HearthstoneNetworkRescue.tracert_plugin.dll";

		public static string FindGameRoot()
		{
			var candidates = new List<string>();
			foreach(var process in Process.GetProcessesByName("Hearthstone"))
			{
				try
				{
					if(process.MainModule != null)
						candidates.Add(Path.GetDirectoryName(process.MainModule.FileName));
				}
				catch
				{
				}
			}

			foreach(var drive in DriveInfo.GetDrives())
			{
				try
				{
					if(!drive.IsReady || drive.DriveType != DriveType.Fixed)
						continue;
					candidates.Add(Path.Combine(drive.RootDirectory.FullName, "Program Files (x86)", "Hearthstone"));
					candidates.Add(Path.Combine(drive.RootDirectory.FullName, "Program Files", "Hearthstone"));
				}
				catch
				{
				}
			}

			return candidates
				.Where(path => !string.IsNullOrWhiteSpace(path))
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.FirstOrDefault(path => File.Exists(GetTargetPath(path)));
		}

		public static TracertShimStatus Inspect(string gameRoot)
		{
			if(string.IsNullOrWhiteSpace(gameRoot))
				return Status(TracertShimState.Missing, "未找到炉石目录；请选择包含 Hearthstone.exe 的目录。");

			var target = GetTargetPath(gameRoot);
			var backup = GetBackupPath(gameRoot);
			if(!File.Exists(Path.Combine(gameRoot, "Hearthstone.exe")))
				return Status(TracertShimState.Missing, "所选目录不包含 Hearthstone.exe。");
			if(!File.Exists(target))
				return Status(TracertShimState.Missing, "找不到 tracert_plugin.dll；请选择正确的炉石安装目录。");

			try
			{
				var targetHash = ComputeHash(target);
				var backupExists = File.Exists(backup);
				var backupHash = backupExists ? ComputeHash(backup) : null;
				if(targetHash == ShimHash && backupHash == OriginalHash)
					return Status(TracertShimState.Installed, "旁路补丁已安装；原 DLL 备份校验正常。");
				if(targetHash == OriginalHash && !backupExists)
					return Status(TracertShimState.Original, "检测到受支持的原版 tracert_plugin.dll；可安装旁路补丁。");
				if(targetHash == ShimHash && !backupExists)
					return Status(TracertShimState.Unsupported, "检测到旁路 DLL，但原 DLL 备份缺失；为防止数据丢失，拒绝操作。");
				return Status(TracertShimState.Unsupported,
					"DLL 版本或备份状态不匹配，已拒绝操作。目标 SHA-256：" + targetHash);
			}
			catch(Exception ex)
			{
				return Status(TracertShimState.Unsupported, "无法检查 DLL：" + ex.Message);
			}
		}

		public static string GetInstallConfirmation(string gameRoot)
		{
			var status = Inspect(gameRoot);
			if(status.State != TracertShimState.Original)
				throw new InvalidOperationException(status.Message);

			var absoluteRoot = Path.GetFullPath(gameRoot);
			return "这是可恢复的实验性 A/B 缓解措施，不是已经证明的通用修复。\n\n"
				+ "将移动原文件：\n" + GetTargetPath(absoluteRoot) + "\n\n"
				+ "原文件备份：\n" + GetBackupPath(absoluteRoot) + "\n\n"
				+ "原 DLL SHA-256：\n" + OriginalHash + "\n\n"
				+ "旁路 DLL SHA-256：\n" + ShimHash + "\n\n"
				+ "不会修改其他游戏文件。是否继续？";
		}

		public static string GetRestoreConfirmation(string gameRoot)
		{
			var status = Inspect(gameRoot);
			if(status.State != TracertShimState.Installed)
				throw new InvalidOperationException(status.Message);

			var absoluteRoot = Path.GetFullPath(gameRoot);
			return "将删除当前旁路 DLL，并恢复已经校验的原 DLL。\n\n"
				+ "当前旁路 DLL：\n" + GetTargetPath(absoluteRoot) + "\n\n"
				+ "原文件备份：\n" + GetBackupPath(absoluteRoot) + "\n\n"
				+ "恢复后的原 DLL SHA-256：\n" + OriginalHash + "\n\n"
				+ "是否继续？";
		}

		public static string Install(string gameRoot)
		{
			EnsureHearthstoneClosed();
			var status = Inspect(gameRoot);
			if(status.State != TracertShimState.Original)
				throw new InvalidOperationException(status.Message);

			var target = GetTargetPath(gameRoot);
			var backup = GetBackupPath(gameRoot);
			var temporary = target + ".hcr-new";
			var shim = ReadShimResource();
			if(ComputeHash(shim) != ShimHash)
				throw new InvalidDataException("内置旁路 DLL 哈希不匹配，程序可能已损坏。");

			if(File.Exists(temporary))
				throw new IOException("发现上次未清理的临时文件：" + temporary);
			File.WriteAllBytes(temporary, shim);
			try
			{
				if(ComputeHash(temporary) != ShimHash)
					throw new InvalidDataException("写入后的旁路 DLL 校验失败。");
				File.Move(target, backup);
				try
				{
					File.Move(temporary, target);
				}
				catch
				{
					if(File.Exists(backup) && !File.Exists(target))
						File.Move(backup, target);
					throw;
				}
			}
			finally
			{
				if(File.Exists(temporary))
					File.Delete(temporary);
			}

			Logger.Write("Installed tracert shim at " + target);
			return "旁路补丁安装成功；原 DLL 已按哈希校验并备份。";
		}

		public static string Restore(string gameRoot)
		{
			EnsureHearthstoneClosed();
			var status = Inspect(gameRoot);
			if(status.State != TracertShimState.Installed)
				throw new InvalidOperationException(status.Message);

			var target = GetTargetPath(gameRoot);
			var backup = GetBackupPath(gameRoot);
			var removedShim = target + ".hcr-remove";
			if(File.Exists(removedShim))
				throw new IOException("发现上次未清理的临时文件：" + removedShim);

			File.Move(target, removedShim);
			try
			{
				File.Move(backup, target);
				if(ComputeHash(target) != OriginalHash)
					throw new InvalidDataException("恢复后的原 DLL 校验失败。");
				File.Delete(removedShim);
			}
			catch
			{
				if(File.Exists(target) && !File.Exists(backup))
					File.Move(target, backup);
				if(!File.Exists(target) && File.Exists(removedShim))
					File.Move(removedShim, target);
				throw;
			}

			Logger.Write("Restored original tracert plugin at " + target);
			return "原版 tracert_plugin.dll 已恢复并通过 SHA-256 校验。";
		}

		private static TracertShimStatus Status(TracertShimState state, string message)
		{
			return new TracertShimStatus { State = state, Message = message };
		}

		private static string GetTargetPath(string gameRoot)
		{
			return Path.Combine(gameRoot ?? string.Empty, "Hearthstone_Data", "Plugins", "x86_64", "tracert_plugin.dll");
		}

		private static string GetBackupPath(string gameRoot)
		{
			return Path.Combine(gameRoot ?? string.Empty, "Hearthstone_Data", "Plugins", "x86_64", "tracert_plugin.original.dll");
		}

		private static byte[] ReadShimResource()
		{
			using(var stream = typeof(TracertShimManager).Assembly.GetManifestResourceStream(ResourceName))
			{
				if(stream == null)
					throw new InvalidDataException("程序中缺少旁路 DLL 资源。");
				using(var memory = new MemoryStream())
				{
					stream.CopyTo(memory);
					return memory.ToArray();
				}
			}
		}

		private static string ComputeHash(string path)
		{
			using(var stream = File.OpenRead(path))
			using(var sha = SHA256.Create())
				return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
		}

		private static string ComputeHash(byte[] data)
		{
			using(var sha = SHA256.Create())
				return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", string.Empty);
		}

		private static void EnsureHearthstoneClosed()
		{
			if(Process.GetProcessesByName("Hearthstone").Any())
				throw new InvalidOperationException("请先完全关闭炉石客户端，再安装或恢复旁路补丁。");
		}
	}

	internal sealed class GameServerEndpoint
	{
		public string Address;
		public int Port;
	}

	internal static class GameServerDetector
	{
		private static readonly Regex AddressPattern = new Regex(
			@"Network\.GotoGameServe\(\).*address=\s*(?<address>\d{1,3}(?:\.\d{1,3}){3}):(?<port>\d+)",
			RegexOptions.Compiled | RegexOptions.CultureInvariant);

		public static GameServerEndpoint TryGetCurrentGameServer()
		{
			try
			{
				var process = Process.GetProcessesByName("Hearthstone")
					.OrderByDescending(p => p.StartTime)
					.FirstOrDefault();
				if(process == null || process.MainModule == null)
					return null;

				var gameDirectory = Path.GetDirectoryName(process.MainModule.FileName);
				if(string.IsNullOrEmpty(gameDirectory))
					return null;
				var logsDirectory = Path.Combine(gameDirectory, "Logs");
				if(!Directory.Exists(logsDirectory))
					return null;

				var logFiles = Directory.GetFiles(logsDirectory, "GameNetLogger*.log", SearchOption.AllDirectories)
					.Select(path => new FileInfo(path))
					.OrderByDescending(file => file.LastWriteTimeUtc);

				foreach(var logFile in logFiles)
				{
					try
					{
						GameServerEndpoint lastEndpoint = null;
						using(var stream = new FileStream(logFile.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
						using(var reader = new StreamReader(stream))
						{
							string line;
							while((line = reader.ReadLine()) != null)
							{
								var match = AddressPattern.Match(line);
								if(!match.Success)
									continue;
								int port;
								if(!int.TryParse(match.Groups["port"].Value, out port))
									continue;
								lastEndpoint = new GameServerEndpoint
								{
									Address = match.Groups["address"].Value,
									Port = port
								};
							}
						}
						if(lastEndpoint != null)
							return lastEndpoint;
					}
					catch(IOException ex)
					{
						Logger.Write("Skipped locked game network log " + logFile.FullName + ": " + ex.Message);
					}
				}
			}
			catch(Exception ex)
			{
				Logger.Write("Game server detection failed: " + ex.Message);
			}
			return null;
		}
	}

	internal sealed class TcpConnectionInfo
	{
		public uint State;
		public uint LocalAddressRaw;
		public uint LocalPortRaw;
		public uint RemoteAddressRaw;
		public uint RemotePortRaw;
		public int ProcessId;
		public string LocalAddress;
		public int LocalPort;
		public string RemoteAddress;
		public int RemotePort;
	}

	internal static class TcpManager
	{
		private const int AddressFamilyInet = 2;
		private const int ErrorInsufficientBuffer = 122;
		private const uint TcpStateEstablished = 5;
		private const uint TcpStateDeleteTcb = 12;

		[DllImport("iphlpapi.dll", SetLastError = true)]
		private static extern uint GetExtendedTcpTable(IntPtr table, ref int size, bool order, int ipVersion, TcpTableClass tableClass, uint reserved);

		[DllImport("iphlpapi.dll", SetLastError = true)]
		private static extern uint SetTcpEntry(ref MibTcpRow row);

		public static List<TcpConnectionInfo> FindHearthstoneGameConnections()
		{
			var processIds = new HashSet<int>(Process.GetProcessesByName("Hearthstone").Select(p => p.Id));
			if(processIds.Count == 0)
				return new List<TcpConnectionInfo>();

			var size = 0;
			var firstResult = GetExtendedTcpTable(IntPtr.Zero, ref size, true, AddressFamilyInet, TcpTableClass.OwnerPidAll, 0);
			if(firstResult != ErrorInsufficientBuffer)
				throw new InvalidOperationException("读取 TCP 表失败，错误代码 " + firstResult);

			var buffer = Marshal.AllocHGlobal(size);
			try
			{
				var result = GetExtendedTcpTable(buffer, ref size, true, AddressFamilyInet, TcpTableClass.OwnerPidAll, 0);
				if(result != 0)
					throw new InvalidOperationException("读取 TCP 表失败，错误代码 " + result);

				var count = Marshal.ReadInt32(buffer);
				var rowPointer = IntPtr.Add(buffer, sizeof(int));
				var rowSize = Marshal.SizeOf(typeof(MibTcpRowOwnerPid));
				var connections = new List<TcpConnectionInfo>();

				for(var i = 0; i < count; i++)
				{
					var row = (MibTcpRowOwnerPid)Marshal.PtrToStructure(rowPointer, typeof(MibTcpRowOwnerPid));
					rowPointer = IntPtr.Add(rowPointer, rowSize);
					var remotePort = ConvertPort(row.RemotePort);

					if(row.State != TcpStateEstablished || !processIds.Contains((int)row.OwningPid))
						continue;
					if(remotePort != 1119 && remotePort != 3724)
						continue;

					var remoteAddress = new IPAddress(row.RemoteAddress).ToString();
					if(remoteAddress.StartsWith("127.", StringComparison.Ordinal))
						continue;

					connections.Add(new TcpConnectionInfo
					{
						State = row.State,
						LocalAddressRaw = row.LocalAddress,
						LocalPortRaw = row.LocalPort,
						RemoteAddressRaw = row.RemoteAddress,
						RemotePortRaw = row.RemotePort,
						ProcessId = (int)row.OwningPid,
						LocalAddress = new IPAddress(row.LocalAddress).ToString(),
						LocalPort = ConvertPort(row.LocalPort),
						RemoteAddress = remoteAddress,
						RemotePort = remotePort
					});
				}

				return connections
					.OrderBy(c => c.ProcessId)
					.ThenBy(c => c.RemoteAddress)
					.ThenBy(c => c.RemotePort)
					.ToList();
			}
			finally
			{
				Marshal.FreeHGlobal(buffer);
			}
		}

		public static uint DeleteConnection(TcpConnectionInfo connection)
		{
			var row = new MibTcpRow
			{
				State = TcpStateDeleteTcb,
				LocalAddress = connection.LocalAddressRaw,
				LocalPort = connection.LocalPortRaw,
				RemoteAddress = connection.RemoteAddressRaw,
				RemotePort = connection.RemotePortRaw
			};
			return SetTcpEntry(ref row);
		}

		private static int ConvertPort(uint networkOrderPort)
		{
			return (ushort)IPAddress.NetworkToHostOrder((short)(networkOrderPort & 0xFFFF));
		}

		private enum TcpTableClass
		{
			OwnerPidAll = 5
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct MibTcpRowOwnerPid
		{
			public uint State;
			public uint LocalAddress;
			public uint LocalPort;
			public uint RemoteAddress;
			public uint RemotePort;
			public uint OwningPid;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct MibTcpRow
		{
			public uint State;
			public uint LocalAddress;
			public uint LocalPort;
			public uint RemoteAddress;
			public uint RemotePort;
		}
	}

	internal static class Logger
	{
		private static readonly string LogDirectory = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"HearthstoneNetworkRescue", "logs");

		public static void Write(string message)
		{
			try
			{
				Directory.CreateDirectory(LogDirectory);
				var path = Path.Combine(LogDirectory, "connection-reset-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
				File.AppendAllText(path, "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "] " + message + Environment.NewLine);
			}
			catch
			{
			}
		}
	}
}
