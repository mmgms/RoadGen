using System.Linq;
using System.Threading.Tasks;
using Godot;

public static class CheckerBoardTextureGenerator
{

	public static async Task<Texture2D> generateAsync(Node node, 
		 Vector2I textureSize, Color color1, Color color2, int num=6)
	{
		var texture = new DrawableTexture2D();
		texture.Setup(textureSize.X, textureSize.Y, DrawableTexture2D.DrawableFormat.Rgba8, color1);

		var width = (int)(textureSize.X/((float)num));

		var colorTexture = new GradientTexture1D();
		var gradient = new Gradient();
		gradient.SetColor(0, color2);
		gradient.SetColor(1, color2);
		colorTexture.Gradient = gradient;

		await node.GetTree().ToSignal(node.GetTree(), SceneTree.SignalName.ProcessFrame);

		foreach (var i in Enumerable.Range(0, num))
		{
			foreach (var j in Enumerable.Range(0, num))
			{
				var rect = new Rect2I(new Vector2I(i, j) * width, new Vector2I(width, width));
				if ((i + j) % 2 == 0)
				{
					
					texture.BlitRect(rect, colorTexture);
				}
			}
			
		}

		return texture;



	}
}