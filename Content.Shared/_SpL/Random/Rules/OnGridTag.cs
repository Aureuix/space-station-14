using Content.Shared.Random.Rules;
using Content.Shared.Tag;
using Robust.Shared.Prototypes;

namespace Content.Shared._SpL.Random.Rules;

public sealed partial class OnGridTagRule : RulesRule
{
    [DataField(required: true)]
    public ProtoId<TagPrototype> gridTag;

    public override bool Check(EntityManager entManager, EntityUid uid)
    {
        if (!entManager.TryGetComponent(uid, out TransformComponent? xform) ||
            xform.GridUid == null)
        {
            return false;
        }

        var tagSystem = entManager.System<TagSystem>();

        if (tagSystem.HasTag(xform.GridUid.Value, gridTag))
            return !Inverted;

        return Inverted;
    }
}