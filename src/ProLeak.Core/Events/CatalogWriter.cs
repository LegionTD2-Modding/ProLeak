using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ProLeak.Core.Gating;
using ProLeak.Core.Text;

namespace ProLeak.Core.Events;

public static class CatalogWriter
{
    public static string Write(IEnumerable<EventSpec> specs)
    {
        var sb = new StringBuilder("[\n");
        var list = specs.OrderBy(s => s.Name, StringComparer.Ordinal).ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var s = list[i];
            var o = new Dictionary<string, object?>
            {
                ["name"] = s.Name,
                ["origin"] = s.Origin.ToString().ToLowerInvariant(),
                ["cancellable"] = s.Cancellable,
                ["post_only"] = s.PostOnly,
                ["edit_capability"] = CapabilityNames.Of(s.EditCapability),
                ["cancel_capability"] = CapabilityNames.Of(s.CancelCapability),
                ["cosmetic"] = s.Cosmetic,
                ["doc"] = s.Doc,
                ["fields"] = s.Fields.Select(f => new Dictionary<string, object?>
                {
                    ["name"] = f.Name,
                    ["type"] = f.Type.ToString().ToLowerInvariant(),
                    ["editable"] = f.Editable,
                    ["cosmetic"] = f.Cosmetic,
                    ["enum"] = f.EnumNames.ToList(),
                    ["refers"] = f.Refers,
                    ["doc"] = f.Doc,
                }).ToList(),
            };
            sb.Append(Json.Write(o)).Append(i + 1 < list.Count ? ",\n" : "\n");
        }
        return sb.Append("]\n").ToString();
    }
}
