using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;

namespace AutoAttach
{
	/// <summary>
	/// This class implements the tool window exposed by this package and hosts a user control.
	/// </summary>
	/// <remarks>
	/// In Visual Studio tool windows are composed of a frame (implemented by the shell) and a pane,
	/// usually implemented by the package implementer.
	/// <para>
	/// This class derives from the ToolWindowPane class provided from the MPF in order to use its
	/// implementation of the IVsUIElementPane interface.
	/// </para>
	/// </remarks>
	[Guid("f2025ba8-a77a-4e47-8193-6ecddd24921b")]
	public class ExeSetup : ToolWindowPane
	{

		public delegate void OnCloseHandler( ExeSetup sender );
		public event OnCloseHandler OnCloseEvent;

		/// <summary>
		/// Initializes a new instance of the <see cref="ExeSetup"/> class.
		/// </summary>
		public ExeSetup() : base(null)
		{
			this.Caption = "ExeSetup";

			// This is the user control hosted by the tool window; Note that, even if this class implements IDisposable,
			// we are not calling Dispose on this object. This is because ToolWindowPane calls Dispose on
			// the object returned by the Content property.
			this.Content = new ExeSetupControl(this);
		}

		public void Callcallback()
		{
			OnCloseEvent?.Invoke(this);
			OnCloseEvent = null;
		}
	}
}
