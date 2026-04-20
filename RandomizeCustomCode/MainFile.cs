using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Random;

namespace RandomizeCustom.RandomizeCustomCode;

//You're recommended but not required to keep all your code in this package and all your assets in the RandomizeCustom folder.
[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "RandomizeCustom"; //At the moment, this is used only for the Logger and harmony names.

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } =
        new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    private static void LogAllChildren(Node parent)
    {
        Logger.Info("Children of " + parent.GetName());
        foreach (var child in parent.GetChildren())
        {
            Logger.Info("  " +  child.GetName() + " (" + child.GetType().Name + ")");
        }
    }
    
    public static void Initialize()
    {
        Harmony harmony = new(ModId);

        harmony.PatchAll();
    }

    [HarmonyPatch]
    public static class RandomizeCustomPatch
    {
        private static NCustomRunScreen? _customRunScreen;
        private static void UntickAllModifiers(Godot.Collections.Array<Node> modifierTickboxes)
        {
            foreach (Node node in modifierTickboxes)
            {
                NRunModifierTickbox modifierTickbox = (NRunModifierTickbox) node;
                modifierTickbox.IsTicked = false;
            }
        }

        private static void TickOnRandomModifier(Rng rng, Godot.Collections.Array<Node> modifierTickboxes)
        {
            int i = rng.NextInt(0, modifierTickboxes.Count - 1);
            NRunModifierTickbox modifierTickbox = (NRunModifierTickbox) modifierTickboxes[i];
            modifierTickbox.IsTicked = true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(NCustomRunScreen))]
        [HarmonyPatch("_Ready")]
        private static void AfterReady(NCustomRunScreen __instance)
        {
            _customRunScreen = __instance;
            Button randomizeButton = new Button();
            randomizeButton.Text = "Randomize";
            randomizeButton.Pressed += () =>
            {
                NCustomRunModifiersList? modifiersList = _customRunScreen.GetNode<NCustomRunModifiersList>("RightContainer/ModifiersList");
                Godot.Collections.Array<Node>? modifierTickboxes = modifiersList.GetNode<VBoxContainer>("ScrollContainer/Mask/Content").GetChildren();
                UntickAllModifiers(modifierTickboxes);
                Rng rng = Rng.Chaotic;
                // TODO: get seed from seed box, or fill seed box
                while (modifiersList.GetModifiersTickedOn().Count < 3)
                {
                    TickOnRandomModifier(rng, modifierTickboxes);
                }
            };
            _customRunScreen.AddChildSafely(randomizeButton);
        }
    }
}