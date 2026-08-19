using System;
using System.Linq;
using System.Text;
using Microsoft.Win32;

#if UNITY_EDITOR_WIN

#elif UNITY_EDITOR_OSX
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
#elif UNITY_EDITOR_LINUX
using System.IO;
using System.Xml;
using System.Xml.Linq;
#endif

namespace Elinis.PlayerPrefsManager.Editors
{
	/// <summary>
	/// Abstract base for cross-platform PlayerPrefs storage access (registry on Windows, plist on Mac, xml on Linux).
	/// </summary>
	public abstract class PlayerPrefsStorageAccessor
	{
		protected readonly string prefPath;
		protected string[] cachedData = Array.Empty<string>();

		protected abstract void FetchKeysFromSystem();

		protected PlayerPrefsStorageAccessor(string pathToPrefs)
		{
			prefPath = pathToPrefs;
		}

		public string[] GetKeys(bool reloadData = true)
		{
			if (reloadData || cachedData.Length == 0)
				FetchKeysFromSystem();
			return cachedData;
		}

		public Action PrefEntryChangedDelegate;
		// ReSharper disable once MemberCanBePrivate.Global
		protected bool ignoreNextChange = false;

		public void IgnoreNextChange()
		{
			ignoreNextChange = true;
		}

		protected virtual void OnPrefEntryChanged()
		{
			if (ignoreNextChange)
			{
				ignoreNextChange = false;
				return;
			}

			PrefEntryChangedDelegate?.Invoke();
		}

		public Action StartLoadingDelegate;
		public Action StopLoadingDelegate;

		public abstract void StartMonitoring();
		public abstract void StopMonitoring();
		public abstract bool IsMonitoring();
	}

#if UNITY_EDITOR_WIN

	public class WindowsPrefStorage : PlayerPrefsStorageAccessor
	{
		private readonly RegistryMonitor monitor;

		public WindowsPrefStorage(string pathToPrefs) : base(pathToPrefs)
		{
			monitor = new RegistryMonitor(RegistryHive.CurrentUser, prefPath);
			monitor.RegChanged += OnRegChanged;
		}

		private void OnRegChanged(object sender, EventArgs e)
		{
			OnPrefEntryChanged();
		}

		protected override void FetchKeysFromSystem()
		{
			cachedData = Array.Empty<string>();

			using (var rootKey = Registry.CurrentUser.OpenSubKey(prefPath))
			{
				if (rootKey != null)
				{
					cachedData = rootKey.GetValueNames();
					rootKey.Close();
				}
			}

			// Clean <key>_h3320113488 naming
			cachedData = cachedData
						 .Where(key => key.Contains("_h"))
						 .Select(key => key[..key.LastIndexOf("_h", StringComparison.Ordinal)])
						 .ToArray();

			EncodeAnsiInPlace();
		}

		public override void StartMonitoring()
		{
			monitor.Start();
		}

		public override void StopMonitoring()
		{
			monitor.Stop();
		}

		public override bool IsMonitoring()
		{
			return monitor.IsMonitoring;
		}

		private void EncodeAnsiInPlace()
		{
			var utf8 = Encoding.UTF8;
			var ansi = Encoding.GetEncoding(1252);

			for (var i = 0; i < cachedData.Length; i++)
			{
				cachedData[i] = utf8.GetString(ansi.GetBytes(cachedData[i]));
			}
		}
	}

#elif UNITY_EDITOR_LINUX
    public class LinuxPrefStorage : PlayerPrefsStorageAccessor
    {
        FileSystemWatcher fileWatcher;

        public LinuxPrefStorage(string pathToPrefs) : base(Path.Combine(Environment.GetEnvironmentVariable("HOME"), pathToPrefs))
        {
            fileWatcher = new FileSystemWatcher();
            fileWatcher.Path = Path.GetDirectoryName(prefPath);
            fileWatcher.NotifyFilter = NotifyFilters.LastAccess | NotifyFilters.LastWrite;
            fileWatcher.Filter = "prefs";
            fileWatcher.Changed += OnWatchedFileChanged;
        }

        protected override void FetchKeysFromSystem()
        {
            cachedData = new string[0];

            if (File.Exists(prefPath))
            {
                XmlReaderSettings settings = new XmlReaderSettings();
                XmlReader reader = XmlReader.Create(prefPath, settings);
                XDocument doc = XDocument.Load(reader);
                cachedData = doc.Element("unity_prefs").Elements().Select(e => e.Attribute("name").Value).ToArray();
            }
        }

        public override void StartMonitoring()
        {
            fileWatcher.EnableRaisingEvents = true;
        }

        public override void StopMonitoring()
        {
            fileWatcher.EnableRaisingEvents = false;
        }

        public override bool IsMonitoring()
        {
            return fileWatcher.EnableRaisingEvents;
        }

        private void OnWatchedFileChanged(object source, FileSystemEventArgs e)
        {
            OnPrefEntryChanged();
        }
    }

#elif UNITY_EDITOR_OSX
    public class MacPrefStorage : PlayerPrefsStorageAccessor
    {
        private FileSystemWatcher fileWatcher;
        private DirectoryInfo prefsDirInfo;
        private String prefsFileNameWithoutExtension;

        public MacPrefStorage(string pathToPrefs) : base(Path.Combine(Environment.GetEnvironmentVariable("HOME"), pathToPrefs))
        {
            prefsDirInfo = new DirectoryInfo(Path.GetDirectoryName(prefPath));
            prefsFileNameWithoutExtension = Path.GetFileNameWithoutExtension(prefPath);

            fileWatcher = new FileSystemWatcher();
            fileWatcher.Path = Path.GetDirectoryName(prefPath);
            fileWatcher.NotifyFilter = NotifyFilters.LastWrite;
            fileWatcher.Filter = Path.GetFileName(prefPath);
            fileWatcher.Created += OnWatchedFileChanged;
        }

        protected override void FetchKeysFromSystem()
        {
            // Workaround to avoid incomplete tmp phase from MAC OS
            foreach (FileInfo info in prefsDirInfo.GetFiles())
            {
                if (info.FullName.Contains(prefsFileNameWithoutExtension) && !info.FullName.EndsWith(".plist"))
                {
                    StartLoadingDelegate?.Invoke();
                    return;
                }
            }
            StopLoadingDelegate?.Invoke();

            cachedData = new string[0];

            if (File.Exists(prefPath))
            {
                string fixedPrefsPath = prefPath.Replace("\"", "\\\"").Replace("'", "\\'").Replace("`", "\\`");
                var cmdStr = string.Format(@"-p '{0}'", fixedPrefsPath);

                string stdOut = String.Empty;
                string errOut = String.Empty;

                var process = new System.Diagnostics.Process();
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.FileName = "plutil";
                process.StartInfo.Arguments = cmdStr;
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;
                process.OutputDataReceived += new DataReceivedEventHandler((sender, evt) => { stdOut += evt.Data + "\n"; });
                process.ErrorDataReceived += new DataReceivedEventHandler((sender, evt) => { errOut += evt.Data + "\n"; });

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();

                MatchCollection matches = Regex.Matches(stdOut, @"(?: "")(.*)(?:"" =>.*)");
                cachedData = matches.Cast<Match>().Select(e => e.Groups[1].Value).ToArray();
            }
        }

        public override void StartMonitoring()
        {
            fileWatcher.EnableRaisingEvents = true;
        }

        public override void StopMonitoring()
        {
            fileWatcher.EnableRaisingEvents = false;
        }

        public override bool IsMonitoring()
        {
            return fileWatcher.EnableRaisingEvents;
        }

        private void OnWatchedFileChanged(object source, FileSystemEventArgs e)
        {
            OnPrefEntryChanged();
        }
    }
#endif
}