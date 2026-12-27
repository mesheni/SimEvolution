namespace SimEvolution.Cli;

public sealed class StyledWriter
{
    private readonly bool _useColor;

    public StyledWriter(TextWriter output, bool useColor)
    {
        Output = output;
        _useColor = useColor;
    }

    public TextWriter Output { get; }

    public void WriteLine(string text = "") => Output.WriteLine(text);

    public string Bold(string text) => Wrap(text, "1");
    public string Dim(string text) => Wrap(text, "2");
    public string Gray(string text) => Wrap(text, "90");
    public string Red(string text) => Wrap(text, "31");
    public string Green(string text) => Wrap(text, "32");
    public string Yellow(string text) => Wrap(text, "33");
    public string Magenta(string text) => Wrap(text, "35");
    public string Cyan(string text) => Wrap(text, "36");
    public string BoldCyan(string text) => Wrap(text, "1;36");
    public string BoldRed(string text) => Wrap(text, "1;31");
    public string BoldYellow(string text) => Wrap(text, "1;33");

    private string Wrap(string text, string code) =>
        _useColor && text.Length > 0 ? $"\x1b[{code}m{text}\x1b[0m" : text;
}
