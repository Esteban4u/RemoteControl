namespace RemoteControl;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Forms.MainForm(args));
    }
}
