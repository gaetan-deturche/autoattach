using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.Design;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Documents;
using Task = System.Threading.Tasks.Task;

namespace AutoAttach
{
	/// <summary>
	/// Command handler
	/// </summary>
	internal sealed class ExeSetupCommand
	{
		/// <summary>
		/// Command ID.
		/// </summary>
		public const int CommandId = 259;
		//public const int CommandId = 0x0100;

		/// <summary>
		/// Command menu group (command set GUID).
		/// </summary>
		public static readonly Guid CommandSet = new Guid("9f58340e-7787-4801-965b-78821acbf3ac");

		/// <summary>
		/// VS Package that provides this command, not null.
		/// </summary>
		private readonly AsyncPackage package;

		/// <summary>
		/// Initializes a new instance of the <see cref="ExeSetupCommand"/> class.
		/// Adds our command handlers for menu (commands must exist in the command table file)
		/// </summary>
		/// <param name="package">Owner package, not null.</param>
		/// <param name="commandService">Command service to add command to, not null.</param>
		private ExeSetupCommand(AsyncPackage package, OleMenuCommandService commandService)
		{
			this.package = package ?? throw new ArgumentNullException(nameof(package));
			commandService = commandService ?? throw new ArgumentNullException(nameof(commandService));

			var menuCommandID = new CommandID(CommandSet, CommandId);
			var menuItem = new MenuCommand(this.Execute, menuCommandID);
			commandService.AddCommand(menuItem);
		}

		/// <summary>
		/// Gets the instance of the command.
		/// </summary>
		public static ExeSetupCommand Instance
		{
			get;
			private set;
		}

		/// <summary>
		/// Gets the service provider from the owner package.
		/// </summary>
		private Microsoft.VisualStudio.Shell.IAsyncServiceProvider ServiceProvider
		{
			get
			{
				return this.package;
			}
		}

		/// <summary>
		/// Initializes the singleton instance of the command.
		/// </summary>
		/// <param name="package">Owner package, not null.</param>
		public static async Task InitializeAsync(AsyncPackage package)
		{
			// Switch to the main thread - the call to AddCommand in ExeSetupCommand's constructor requires
			// the UI thread.
			await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

			OleMenuCommandService commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
			Instance = new ExeSetupCommand(package, commandService);
		}

		/// <summary>
		/// Shows the tool window when the menu item is clicked.
		/// </summary>
		/// <param name="sender">The event sender.</param>
		/// <param name="e">The event args.</param>
		private void Execute(object sender, EventArgs e)
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			// Get the instance number 0 of this tool window. This window is single instance so this instance
			// is actually the only one.
			// The last flag is set to true so that if the tool window does not exists it will be created.
			ToolWindowPane window = this.package.FindToolWindow(typeof(ExeSetup), 0, true);
			if ((null == window) || (null == window.Frame))
			{
				throw new NotSupportedException("Cannot create tool window");
			}
			ExeSetup winExeSetup = window as ExeSetup;
			ExeSetupControl exeSetupControl = winExeSetup.Content as ExeSetupControl;
			AutoAttachPackage attachPackage = package as AutoAttachPackage;
			exeSetupControl.Collection.Clear();
			foreach( String name in attachPackage.ExeList )
			{
				exeSetupControl.Collection.Add( new ExeName(name) );
			}

			IVsWindowFrame windowFrame = (IVsWindowFrame)window.Frame;
			Microsoft.VisualStudio.ErrorHandler.ThrowOnFailure(windowFrame.Show());
			winExeSetup.OnCloseEvent += OnWindowsClosed;
		}

		public void OnWindowsClosed( ExeSetup winExeSetup )
		{
			ExeSetupControl exeSetupControl = winExeSetup.Content as ExeSetupControl;
			AutoAttachPackage attachPackage = package as AutoAttachPackage;
			attachPackage.ExeList.Clear();
			foreach( ExeName name in exeSetupControl.Collection )
			{
				attachPackage.ExeList.Add( name.Name );
			}
		}
	}
}
