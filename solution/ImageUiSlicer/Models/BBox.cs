namespace ImageUiSlicer.Models;

public readonly record struct BBox(int X, int Y, int W, int H)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public int Right => X + W;

    [System.Text.Json.Serialization.JsonIgnore]
    public int Bottom => Y + H;
}
