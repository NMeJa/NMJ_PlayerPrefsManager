using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace Elinis.PlayerPrefsManager.Editors
{
	[SuppressMessage("ReSharper", "StringLiteralTypo")]
	[SuppressMessage("ReSharper", "IdentifierTypo")]
	public sealed class RegistryMonitor : IDisposable
	{
#region P/Invoke

		[DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
		private static extern int RegOpenKeyEx(IntPtr hKey, string subKey, uint options, int samDesired, out IntPtr phkResult);

		[DllImport("advapi32.dll", SetLastError = true)]
		private static extern int RegNotifyChangeKeyValue(IntPtr hKey, bool bWatchSubtree, RegChangeNotifyFilter dwNotifyFilter, IntPtr hEvent, bool fAsynchronous);

		[DllImport("advapi32.dll", SetLastError = true)]
		private static extern int RegCloseKey(IntPtr hKey);

		private const int KEY_QUERY_VALUE = 0x0001;
		private const int KEY_NOTIFY = 0x0010;
		private const int STANDARD_RIGHTS_READ = 0x00020000;

		// ReSharper disable InconsistentNaming
		private static readonly IntPtr HKEY_CLASSES_ROOT = new(unchecked((int)0x80000000));
		private static readonly IntPtr HKEY_CURRENT_USER = new(unchecked((int)0x80000001));
		private static readonly IntPtr HKEY_LOCAL_MACHINE = new(unchecked((int)0x80000002));
		private static readonly IntPtr HKEY_USERS = new(unchecked((int)0x80000003));
		private static readonly IntPtr HKEY_PERFORMANCE_DATA = new(unchecked((int)0x80000004));
		private static readonly IntPtr HKEY_CURRENT_CONFIG = new(unchecked((int)0x80000005));
		private static readonly IntPtr HKEY_DYN_DATA = new(unchecked((int)0x80000006));
		// ReSharper restore InconsistentNaming

#endregion

#region Event handling

		public event EventHandler RegChanged;

		private void OnRegChanged()
		{
			var handler = RegChanged;
			handler?.Invoke(this, null);
		}

		public event ErrorEventHandler Error;

		private void OnError(Exception e)
		{
			var handler = Error;
			handler?.Invoke(this, new ErrorEventArgs(e));
		}

#endregion

#region Private member variables

		private IntPtr _registryHive;
		private string _registrySubName;
		private readonly object _threadLock = new();
		private Thread _thread;
		private bool _disposed = false;
		private readonly ManualResetEvent _eventTerminate = new(false);

		private RegChangeNotifyFilter _regFilter = RegChangeNotifyFilter.Key | RegChangeNotifyFilter.Attribute | RegChangeNotifyFilter.Value | RegChangeNotifyFilter.Security;

#endregion

		public RegistryMonitor(RegistryKey registryKey)
		{
			InitRegistryKey(registryKey.Name);
		}

		public RegistryMonitor(string name)
		{
			if (string.IsNullOrEmpty(name))
				throw new ArgumentNullException(nameof(name));
			InitRegistryKey(name);
		}

		public RegistryMonitor(RegistryHive registryHive, string subKey)
		{
			InitRegistryKey(registryHive, subKey);
		}

		public void Dispose()
		{
			Stop();
			_disposed = true;
			GC.SuppressFinalize(this);
		}

		public RegChangeNotifyFilter RegChangeNotifyFilter
		{
			get => _regFilter;
			set
			{
				lock (_threadLock)
				{
					if (IsMonitoring) throw new InvalidOperationException("Monitoring thread is already running");
					_regFilter = value;
				}
			}
		}

#region Initialization

		private void InitRegistryKey(RegistryHive hive, string name)
		{
			_registryHive = hive switch
			{
				RegistryHive.ClassesRoot     => HKEY_CLASSES_ROOT,
				RegistryHive.CurrentConfig   => HKEY_CURRENT_CONFIG,
				RegistryHive.CurrentUser     => HKEY_CURRENT_USER,
				RegistryHive.LocalMachine    => HKEY_LOCAL_MACHINE,
				RegistryHive.PerformanceData => HKEY_PERFORMANCE_DATA,
				RegistryHive.Users           => HKEY_USERS,
				RegistryHive.DynData         => throw new NotImplementedException(),
				_                            => throw new InvalidEnumArgumentException(nameof(hive), (int)hive, typeof(RegistryHive))
			};

			_registrySubName = name;
		}

		private void InitRegistryKey(string name)
		{
			var nameParts = name.Split('\\');

			switch (nameParts[0])
			{
				case "HKEY_CLASSES_ROOT":
				case "HKCR":
					_registryHive = HKEY_CLASSES_ROOT;
					break;
				case "HKEY_CURRENT_USER":
				case "HKCU":
					_registryHive = HKEY_CURRENT_USER;
					break;
				case "HKEY_LOCAL_MACHINE":
				case "HKLM":
					_registryHive = HKEY_LOCAL_MACHINE;
					break;
				case "HKEY_USERS":
					_registryHive = HKEY_USERS;
					break;
				case "HKEY_CURRENT_CONFIG":
					_registryHive = HKEY_CURRENT_CONFIG;
					break;
				default:
					_registryHive = IntPtr.Zero;
					throw new ArgumentException("The registry hive '" + nameParts[0] + "' is not supported", "value");
			}

			_registrySubName = string.Join("\\", nameParts, 1, nameParts.Length - 1);
		}

#endregion

		public bool IsMonitoring => _thread != null;

		public void Start()
		{
			if (_disposed) throw new ObjectDisposedException(null, "This instance is already disposed");
			lock (_threadLock)
			{
				if (IsMonitoring) return;
				_eventTerminate.Reset();
				_thread = new Thread(MonitorThread) { IsBackground = true };
				_thread.Start();
			}
		}

		public void Stop()
		{
			if (_disposed) throw new ObjectDisposedException(null, "This instance is already disposed");
			lock (_threadLock)
			{
				var thread = _thread;
				if (thread == null) return;
				_eventTerminate.Set();
				thread.Join();
			}
		}

		private void MonitorThread()
		{
			try
			{
				ThreadLoop();
			}
			catch (Exception e)
			{
				OnError(e);
			}

			_thread = null;
		}

		private void ThreadLoop()
		{
			var result = RegOpenKeyEx(_registryHive, _registrySubName, 0, STANDARD_RIGHTS_READ | KEY_QUERY_VALUE | KEY_NOTIFY, out var registryKey);
			if (result != 0) throw new Win32Exception(result);
			try
			{
				var eventNotify = new AutoResetEvent(false);
				var waitHandles = new WaitHandle[] { eventNotify, _eventTerminate };
				while (!_eventTerminate.WaitOne(0, true))
				{
					result = RegNotifyChangeKeyValue(registryKey, true, _regFilter, eventNotify.SafeWaitHandle.DangerousGetHandle(), true);
					if (result != 0) throw new Win32Exception(result);
					if (WaitHandle.WaitAny(waitHandles) == 0) OnRegChanged();
				}
			}
			finally
			{
				if (registryKey != IntPtr.Zero) RegCloseKey(registryKey);
			}
		}
	}

	[Flags]
	public enum RegChangeNotifyFilter
	{
		Key = 1,
		Attribute = 2,
		Value = 4,
		Security = 8,
	}
}