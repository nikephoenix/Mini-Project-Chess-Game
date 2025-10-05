// This is Bradley Lloyd's Mini-Project for a Game of Chess

using System;
using System.Windows.Forms;


namespace Mini_Project_Chess_Game
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // This starts the WinForms application and shows the main window.

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm()); // Start MainForm
        }
    }
}