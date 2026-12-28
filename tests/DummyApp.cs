using System;
using System.Windows.Forms;

internal static class DummyApp
{
    [STAThread]
    private static void Main()
    {
        Application.Run(new ApplicationContext());
    }
}
