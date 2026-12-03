// anything the continue save writes to disk the way it was at the last checkpoint
public interface IContinueState
{
    // the state at the last checkpoint as one line of text
    string SaveText();

    // puts a line from the save back as the state at the checkpoint
    void LoadText(string text);
}