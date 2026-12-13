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

		var middleLineSpacingPerc = 0.3f;
		var middleLineSpacing = (int)(textureSize.X * middleLineSpacingPerc);

		var offset = (int)(textureSize.Y * lineOffsetPerc);
		var lineWidth = (int)(textureSize.Y * linePerc);
		var topLineRect = new Rect2I(new Vector2I(0, offset), new Vector2I(textureSize.X, lineWidth));
		var bottomLineRect = new Rect2I(new Vector2I(0, (int)(textureSize.Y - 2 * offset)), new Vector2I(textureSize.X, lineWidth));

		var middleLineLength = textureSize.X - 2 * middleLineSpacing;
		var middleLineRect1 = new Rect2I(new Vector2I((int)(middleLineSpacing * 0.5f), (int)(textureSize.Y/2 - lineWidth/2)), new Vector2I(middleLineLength, lineWidth));
		var middleLineRect2 = new Rect2I(new Vector2I((int)(middleLineSpacing * 1.5f), (int)(textureSize.Y/2 - lineWidth/2)), new Vector2I(middleLineLength, lineWidth));

		var lineColorTexture = new GradientTexture1D();
		var gradient = new Gradient();
		gradient.SetColor(0, lineColor);
		gradient.SetColor(1, lineColor);
		lineColorTexture.Gradient = gradient;

		await node.GetTree().ToSignal(node.GetTree(), SceneTree.SignalName.ProcessFrame);

		texture.BlitRect(topLineRect, lineColorTexture);
		texture.BlitRect(middleLineRect1, lineColorTexture);
		texture.BlitRect(middleLineRect2, lineColorTexture);
		texture.BlitRect(bottomLineRect, lineColorTexture);

		return texture;



	}
}