using System.Collections.ObjectModel;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace AutoAttach
{
	/// <summary>
	/// Interaction logic for ExeSetupControl.
	/// </summary>

	public class ExeName
	{
		public ExeName()
		{
			Name = "";
		}

		public ExeName(String name)
		{
			Name = name;
		}
		public String Name { get; set; }
	}
	
	public partial class ExeSetupControl : UserControl
	{
		public ObservableCollection<ExeName> Collection { get; set; }
		private ExeSetup Window;

		/// <summary>
		/// Initializes a new instance of the <see cref="ExeSetupControl"/> class.
		/// </summary>
		public ExeSetupControl( ExeSetup window )
		{
			Window = window;
			Collection = new ObservableCollection<ExeName>();
			this.InitializeComponent();
		}

		/// <summary>
		/// Handles click on the button by displaying a message box.
		/// </summary>
		/// <param name="sender">The event sender.</param>
		/// <param name="e">The event args.</param>
		[SuppressMessage("Microsoft.Globalization", "CA1300:SpecifyMessageBoxOptions", Justification = "Sample code")]
		[SuppressMessage("StyleCop.CSharp.NamingRules", "SA1300:ElementMustBeginWithUpperCaseLetter",
			Justification = "Default event handler naming pattern")]
		private void button1_Click(object sender, RoutedEventArgs e)
		{
			Window.Callcallback();

			IVsWindowFrame windowFrame = (IVsWindowFrame)Window.Frame;
			windowFrame.Hide();
		}
	}
}