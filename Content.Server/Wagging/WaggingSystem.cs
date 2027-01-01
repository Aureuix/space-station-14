using Content.Server.Actions; //Starlight
using Content.Server.Humanoid;
using Content.Shared.Cloning.Events;
using Content.Shared._Starlight.Humanoid.Markings;
using Content.Shared.Actions;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Mobs;
using Content.Shared.Toggleable;
using Content.Shared.Wagging;
using Robust.Shared.Prototypes;
using Content.Server.Administration.Commands;
using System.Linq;

namespace Content.Server.Wagging;

/// <summary>
/// Adds an action to toggle wagging animation for tails markings that supporting this
/// </summary>
public sealed class WaggingSystem : EntitySystem
{
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly HumanoidAppearanceSystem _humanoidAppearance = default!;
    //[Dependency] private readonly IPrototypeManager _prototype = default!; // Starlight-removed - we dropped the last use of this from upstream

    [Dependency] private readonly StarlightMarkingSystem _starlightMarking = default!; //starlight edit

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<WaggingComponent, ComponentShutdown>(OnWaggingShutdown);
        SubscribeLocalEvent<WaggingComponent, ToggleActionEvent>(OnWaggingToggle);
        SubscribeLocalEvent<WaggingComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<WaggingComponent, CloningEvent>(OnCloning);
    }

    private void OnCloning(Entity<WaggingComponent> ent, ref CloningEvent args)
    {
        if (!args.Settings.EventComponents.Contains(Factory.GetRegistration(ent.Comp.GetType()).Name))
            return;

        EnsureComp<WaggingComponent>(args.CloneUid);
    }

    private void OnWaggingShutdown(EntityUid uid, WaggingComponent component, ComponentShutdown args)
    {
        // So it doesn't just keep wagging when the comp's VV'd
        if (component.Wagging)
            TryToggleWagging(uid, component);
        _actions.RemoveAction(uid, component.ActionEntity);
    }

    private void OnWaggingToggle(EntityUid uid, WaggingComponent component, ref ToggleActionEvent args)
    {
        if (args.Handled)
            return;

        TryToggleWagging(uid, wagging: component);
    }

    private void OnMobStateChanged(EntityUid uid, WaggingComponent component, MobStateChangedEvent args)
    {
        if (component.Wagging)
            TryToggleWagging(uid, wagging: component);
    }

    public bool TryToggleWagging(EntityUid uid, WaggingComponent? wagging = null, HumanoidAppearanceComponent? humanoid = null)
    {
        if (!Resolve(uid, ref wagging, ref humanoid))
            return false;

        if (!humanoid.MarkingSet.Markings.TryGetValue(MarkingCategories.Tail, out var markings))
            return false;

        if (markings.Count == 0)
            return false;

        // starlight start, rewritten/fixed for Kin Bin
        string? target;
        if (!wagging.Wagging)
        {
            if (!_starlightMarking.TryGetWaggingId(markings[0].MarkingId, out target))
            {
                Log.Error($"{markings[0].MarkingId} doesn't have a wagging variant!");
                return false;
            }
            wagging.BaseMarking = markings[0].MarkingId;
            wagging.BaseColors = (List<Color>)markings[0].MarkingColors;

            _humanoidAppearance.SetMarkingId(uid, MarkingCategories.Tail, 0, target, humanoid: humanoid);

            // Because otherwise the tip will always be white if it's a single-color marking
            if (wagging.BaseColors.Count < markings[0].MarkingColors.Count)
            {
                List<Color> expand = wagging.BaseColors.ToList<Color>();
                while (expand.Count <= markings[0].MarkingColors.Count)
                {
                    expand.Add(expand.Last());
                }
                _humanoidAppearance.SetMarkingColor(uid, MarkingCategories.Tail, 0, expand);
            }
        }
        else
        {
            _humanoidAppearance.SetMarkingId(uid, MarkingCategories.Tail, 0, wagging.BaseMarking, humanoid: humanoid);
            _humanoidAppearance.SetMarkingColor(uid, MarkingCategories.Tail, 0, wagging.BaseColors);
        }

        wagging.Wagging = !wagging.Wagging;
        // starlight end

        return true;
    }
}
