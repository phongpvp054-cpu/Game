var workspace = studio.project.workspace;
var source = "D:/UnityProject/Game/MonkeyCrush/Assets/Gameplay/Fruit_Select_01.wav";
studio.project.importAudioFile(source);
var event = workspace.addEvent("Gameplay/Fruit_Select", false);
var sound = event.masterTrack.addSound(event.timeline, "SingleSound", 0, 1);
sound.audioFile = workspace.masterAssetFolder.getAsset("Gameplay/Fruit_Select_01.wav");
studio.project.save();
studio.project.build();
