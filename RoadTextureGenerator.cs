using System.Threading.Tasks;
using Godot;

public static class RoadTextureGenerator
{

	public static async Task<Texture2D> generateAsync(Node node, 
		Color roadColor, Color lineColor, Vector2I textureSize, float linePerc= 0.1f, float lineOffsetPerc= 0.1f)
	{
		// var subviewPort = new SubViewport();
		// parent.AddChild(subviewPort);
		// subviewPort.Size = textureSize;

		var texture = new DrawableTexture2D();
		texture.Setup(textureSize.X, textureSize.Y, DrawableTexture2D.DrawableFormat.Rgba8, roadColor);

		var offset = (int)(textureSize.X * lineOffsetPerc);
		var lineWidth = (int)(textureSize.X * linePerc);
		var topLineRect = new Rect2I(new Vector2I(0, offset), new Vector2I(textureSize.X, lineWidth));
		var bottomLineRect = new Rect2I(new Vector2I(0, (int)(textureSize.X - 2 * offset)), new Vector2I(textureSize.X, lineWidth));

		var lineColorTexture = new GradientTexture1D();
		var gradient = new Gradient();
		gradient.SetColor(0, lineColor);
		gradient.SetColor(1, lineColor);
		lineColorTexture.Gradient = gradient;

		await node.GetTree().ToSignal(node.GetTree(), SceneTree.SignalName.ProcessFrame);

		texture.BlitRect(topLineRect, lineColorTexture);
		texture.BlitRect(bottomLineRect, lineColorTexture);

		return texture;



	}
}