using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Modifiers;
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

        private static List<ModifierModel> RollModifiers()
        {
            Rng rng = Rng.Chaotic;
            List<ModifierModel> modifierModelList = new List<ModifierModel>();
            List<ModifierModel> items = ModelDb.GoodModifiers.ToList<ModifierModel>().StableShuffle<ModifierModel>(rng);
            for (int index = 0; index < 2; ++index)
            {
                ModifierModel canonicalModifier = rng.NextItem<ModifierModel>((IEnumerable<ModifierModel>) items);
                ModifierModel modifierModel1 = canonicalModifier != null ? canonicalModifier.ToMutable() : throw new InvalidOperationException("There were not enough good modifiers to fill the daily!");
                if (modifierModel1 is CharacterCards characterCards)
                {
                    characterCards.CharacterModel = rng.NextItem<CharacterModel>(ModelDb.AllCharacters).Id;
                }
                modifierModelList.Add(modifierModel1);
                items.Remove(canonicalModifier);
                IReadOnlySet<ModifierModel> readOnlySet = ModelDb.MutuallyExclusiveModifiers.FirstOrDefault<IReadOnlySet<ModifierModel>>((Func<IReadOnlySet<ModifierModel>, bool>) (s => s.Contains(canonicalModifier)));
                if (readOnlySet != null)
                {
                    foreach (ModifierModel modifierModel2 in (IEnumerable<ModifierModel>) readOnlySet)
                        items.Remove(modifierModel2);
                }
            }
            modifierModelList.Add(rng.NextItem<ModifierModel>((IEnumerable<ModifierModel>) ModelDb.BadModifiers).ToMutable());
            return modifierModelList;
        }

        private static void TickOnRandomModifiers(Godot.Collections.Array<Node> modifierTickboxes)
        {
            List<ModifierModel> randomModifiers = RollModifiers();
            foreach (Node node in modifierTickboxes)
            {
                NRunModifierTickbox runModifierTickbox = (NRunModifierTickbox)node;
                Logger.Info(runModifierTickbox.Modifier == null ? "null modifier" :
                    runModifierTickbox.Modifier.Title.GetRawText());
                bool isTicked = false;
                foreach (ModifierModel modifierModel in randomModifiers)
                {
                    if (modifierModel.IsEquivalent(runModifierTickbox.Modifier))
                    {
                        isTicked = true;
                        break;
                    }
                }
                runModifierTickbox.IsTicked = isTicked;
            }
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
                // TODO: get seed from seed box, or fill seed box
                TickOnRandomModifiers(modifierTickboxes);
            };
            _customRunScreen.AddChildSafely(randomizeButton);
        }
    }
}