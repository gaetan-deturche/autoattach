using Microsoft.VisualStudio.Shell;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Documents;
using Microsoft.VisualStudio.Shell.Interop;
using System.Management;
using EnvDTE;
using Process = EnvDTE.Process;
using Task = System.Threading.Tasks.Task;
using EnvDTE80;
using System.Data.Common;

namespace AutoAttach
{
	/// <summary>
	/// This is the class that implements the package exposed by this assembly.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The minimum requirement for a class to be considered a valid package for Visual Studio
	/// is to implement the IVsPackage interface and register itself with the shell.
	/// This package uses the helper classes defined inside the Managed Package Framework (MPF)
	/// to do it: it derives from the Package class that provides the implementation of the
	/// IVsPackage interface and uses the registration attributes defined in the framework to
	/// register itself and its components with the shell. These attributes tell the pkgdef creation
	/// utility what data to put into .pkgdef file.
	/// </para>
	/// <para>
	/// To get loaded into VS, the package must be referred by &lt;Asset Type="Microsoft.VisualStudio.VsPackage" ...&gt; in .vsixmanifest file.
	/// </para>
	/// </remarks>
	[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
	[Guid(AutoAttachPackage.PackageGuidString)]
	[ProvideMenuResource("Menus.ctmenu", 1)]
	[ProvideToolWindow(typeof(ExeSetup))]
	public sealed class AutoAttachPackage : AsyncPackage
	{
		/// <summary>
		/// AutoAttachPackage GUID string.
		/// </summary>
		public const string PackageGuidString = "39f80568-54a9-4bab-9dd8-9234a3df53bb";

		public List<String> ExeList = new List<string>();

		protected ManagementEventWatcher startWatch;

		#region Package Members

		/// <summary>
		/// Initialization of the package; this method is called right after the package is sited, so this is the place
		/// where you can put all the initialization code that rely on services provided by VisualStudio.
		/// </summary>
		/// <param name="cancellationToken">A cancellation token to monitor for initialization cancellation, which can occur when VS is shutting down.</param>
		/// <param name="progress">A provider for progress updates.</param>
		/// <returns>A task representing the async work of package initialization, or an already completed task if there is none. Do not return null from this method.</returns>
		protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
		{
			// When initialized asynchronously, the current thread may be a background thread at this point.
			// Do any initialization that requires the UI thread after switching to the UI thread.
			await this.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
		    await ExeSetupCommand.InitializeAsync(this);

		    try
		    {
			    string queryString = "SELECT * FROM __InstanceCreationEvent WITHIN .025 WHERE TargetInstance ISA 'Win32_Process'";
			    startWatch = new ManagementEventWatcher(@"\\.\root\CIMV2", queryString);
			    startWatch.EventArrived += startWatch_EventArrived;
			    startWatch.Start();
		    }
		    catch (Exception e)
		    {
			    Console.WriteLine(e);
		    }
		}

		#endregion

		public void startWatch_EventArrived(object sender, EventArrivedEventArgs e)
		{
			String startingExeName = "";
			int processId = 0;
			try
			{
				var targetInstance = ((System.Management.ManagementBaseObject)e.NewEvent.Properties["TargetInstance"].Value);
				startingExeName = targetInstance.Properties["Caption"].Value.ToString();
				processId = int.Parse(targetInstance.Properties["ProcessId"].Value.ToString());
				//var parentProcessId = (uint)targetInstance.Properties["ParentProcessId"].Value;
			}
			catch (Exception exception)
			{
				Console.WriteLine(exception);
			}

			if( ExeList.Contains(startingExeName) )
			{
				try
				{
					using (System.Diagnostics.Process chosen = System.Diagnostics.Process.GetProcessById(processId))
					{
						SuspendProcess(chosen);
						Attach(chosen);
						ResumeProcess(chosen);
					}
				}
				catch(Exception exception)
				{

				}
			}
		}

		public void Attach(System.Diagnostics.Process process)
		{
			// Reference Visual Studio core
			DTE dte = GetService(typeof (SDTE)) as DTE;
  
			// Try loop - Visual Studio may not respond the first time.
			int tryCount = 5;
			while (tryCount-- > 0)
			{
				try
				{
					Processes processes = dte.Debugger.LocalProcesses;
					foreach (Process proc in processes.Cast<Process>().Where(
						         proc => proc.Name.IndexOf(process.ProcessName) != -1))
					{
						proc.Attach();
						Debug.WriteLine(String.Format
							("Attached to process {0} successfully.", process.ProcessName));
						break;
					}
					break;
				}
				catch (COMException)
				{
					System.Threading.Thread.Sleep(1000);
				}
			}
		}


		[Flags]
		public enum ThreadAccess : int
		{
			TERMINATE = (0x0001),
			SUSPEND_RESUME = (0x0002),
			GET_CONTEXT = (0x0008),
			SET_CONTEXT = (0x0010),
			SET_INFORMATION = (0x0020),
			QUERY_INFORMATION = (0x0040),
			SET_THREAD_TOKEN = (0x0080),
			IMPERSONATE = (0x0100),
			DIRECT_IMPERSONATION = (0x0200)
		}

		[DllImport("kernel32.dll")]
		static extern IntPtr OpenThread(ThreadAccess dwDesiredAccess, bool bInheritHandle, uint dwThreadId);
		[DllImport("kernel32.dll")]
		static extern uint SuspendThread(IntPtr hThread);
		[DllImport("kernel32.dll")]
		static extern int ResumeThread(IntPtr hThread);
		[DllImport("kernel32", CharSet = CharSet.Auto,SetLastError = true)]
		static extern bool CloseHandle(IntPtr handle);


		private static void SuspendProcess(System.Diagnostics.Process process)
		{
			foreach (ProcessThread pT in process.Threads)
			{
				IntPtr pOpenThread = OpenThread(ThreadAccess.SUSPEND_RESUME, false, (uint)pT.Id);

				if (pOpenThread == IntPtr.Zero)
				{
					continue;
				}

				SuspendThread(pOpenThread);

				CloseHandle(pOpenThread);
			}
		}

		public static void ResumeProcess(System.Diagnostics.Process process)
		{
			if (process.ProcessName == string.Empty)
				return;

			foreach (ProcessThread pT in process.Threads)
			{
				IntPtr pOpenThread = OpenThread(ThreadAccess.SUSPEND_RESUME, false, (uint)pT.Id);

				if (pOpenThread == IntPtr.Zero)
				{
					continue;
				}

				var suspendCount = 0;
				do
				{
					suspendCount = ResumeThread(pOpenThread);
				} while (suspendCount > 0);

				CloseHandle(pOpenThread);
			}
		}
	}
}
