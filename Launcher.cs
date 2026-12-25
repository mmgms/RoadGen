using Godot;
using System;

public partial class Launcher : Node
{
	private string mainScene = "res://main.tscn";
	private string testSfxScene = "res://test_sfx.tscn";
	public override void _Ready()
	{
		_ = launchScene();
	}

	private async System.Threading.Tasks.Task launchScene()
	{
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		var sceneToLaunch = mainScene;
		// sceneToLaunch = testSfxScene;
		GetTree().ChangeSceneToFile(sceneToLaunch);
	}
}
