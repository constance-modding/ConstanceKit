using System;
using Constance;
using HarmonyLib;
using UnityEngine.EventSystems;

namespace ConstanceKit;

// The journal panel inherits AConUiPanel<PageType>.OnCancel unchanged and it is the only public virtual
// Cancel entry point on the panel chain, so it is the one place that sees both keyboard Escape and
// gamepad B while the journal is the top panel (research topic 3).
[HarmonyPatch(typeof(AConUiPanel<IConUiPanel_Journal.PageType>), "OnCancel")]
internal static class ModsBackPatch
{
    private static bool Prefix(AConUiPanel<IConUiPanel_Journal.PageType> __instance, BaseEventData eventData)
    {
        // Mono may share the enum instantiation's code with sibling instantiations; only the journal
        // panel should react.
        if (__instance is not CConUiPanel_Journal)
        {
            return true;
        }
        ConUiJournalPage_Mods? page = ConUiJournalPage_Mods.JournalInstance;
        if (page != null && page.gameObject.activeInHierarchy && page.TryGoBackToList())
        {
            eventData.Use();
            return false;
        }
        return true;
    }
}