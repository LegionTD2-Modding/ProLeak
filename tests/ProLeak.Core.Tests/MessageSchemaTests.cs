using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Net;
using Xunit;

// Stand-ins with the game's base type name, so the schema code sees what it sees in Natives.
namespace aag.Natives.Lib.Networking.Common
{
    public abstract class GenericMessage { }
}

namespace ProLeak.Core.Tests
{
    public enum TestColor { Red, Blue }

    public sealed class Inner { public int x; }

    public sealed class TestOutMessage : aag.Natives.Lib.Networking.Common.GenericMessage
    {
        public string message = "";
        public bool allChat;
        public ushort count;
        public TestColor color;
        public string skin = "";
        public Inner inner = new();
        public int[] list = Array.Empty<int>();
    }

    public sealed class TestInMessage : aag.Natives.Lib.Networking.Common.GenericMessage
    {
        public float ratio;
        public List<int> ids = new();
        public Dictionary<string, List<Inner>[]> byName = new();
    }

    public sealed class TestEquipMessage : aag.Natives.Lib.Networking.Common.GenericMessage
    {
        public string itemId = "";
    }

    public class MessageSchemaTests
    {
        private static readonly CosmeticTable Cosmetics = CosmeticTable.Parse(
            "messages: [TestEquipMessage]\nfields: [TestOutMessage.skin]\ntypes: [A.B]\nmethods: [\"A.C:set_X\"]\n");

        private static IReadOnlyList<EventSpec> Events() => MessageSchema.Events(new[]
        {
            new MessageInfo(typeof(TestOutMessage), 1, 11),
            new MessageInfo(typeof(TestInMessage), 2, 32),
            new MessageInfo(typeof(TestEquipMessage), 0, 5),
        }, Cosmetics);

        [Fact]
        public void TagDecidesDirection()
        {
            var names = Events().Select(e => e.Name).OrderBy(n => n).ToArray();
            Assert.Equal(new[] { "net.in.TestEquipMessage", "net.in.TestInMessage", "net.out.TestEquipMessage", "net.out.TestOutMessage" }, names);
        }

        [Fact]
        public void FieldKindsEditabilityAndCosmetics()
        {
            var e = Events().Single(x => x.Name == "net.out.TestOutMessage");
            Assert.Equal(new[] { "message", "allChat", "count", "color", "skin", "inner", "list" }, e.Fields.Select(f => f.Name));
            Assert.Equal(FieldType.String, e.Field("message")!.Type);
            Assert.Equal(FieldType.Bool, e.Field("allChat")!.Type);
            Assert.Equal(FieldType.Integer, e.Field("count")!.Type);
            Assert.Equal(FieldType.Enum, e.Field("color")!.Type);
            Assert.Equal(new[] { "Red", "Blue" }, e.Field("color")!.EnumNames);
            Assert.Equal(FieldType.Object, e.Field("inner")!.Type);
            Assert.Equal(FieldType.List, e.Field("list")!.Type);
            Assert.False(e.Field("inner")!.Editable);
            Assert.False(e.Field("list")!.Editable);
            Assert.True(e.Field("message")!.Editable);
            Assert.True(e.Field("skin")!.Cosmetic);
            Assert.False(e.Field("message")!.Cosmetic);
        }

        [Fact]
        public void AFieldNamesItsTypeAsAReaderWritesIt()
        {
            var e = Events().Single(x => x.Name == "net.in.TestInMessage");
            Assert.Equal("Single field of TestInMessage.", e.Field("ratio")!.Doc);
            Assert.Equal("List of Int32 field of TestInMessage.", e.Field("ids")!.Doc);
            Assert.Equal("Dictionary of String and List of Inner[] field of TestInMessage.", e.Field("byName")!.Doc);
        }

        [Fact]
        public void CapabilitiesByDirectionAndCosmeticMessages()
        {
            var ev = Events();
            var outE = ev.Single(x => x.Name == "net.out.TestOutMessage");
            var inE = ev.Single(x => x.Name == "net.in.TestInMessage");
            Assert.Equal((Capability.Actions, Capability.Actions), (outE.EditCapability, outE.CancelCapability));
            Assert.Equal((Capability.Observe, Capability.Observe), (inE.EditCapability, inE.CancelCapability));
            Assert.True(ev.Single(x => x.Name == "net.out.TestEquipMessage").Cosmetic);
            Assert.False(outE.Cosmetic);
        }

        [Fact]
        public void EmbeddedTableLoadsAndAnswers()
        {
            var t = CosmeticTable.Default;
            Assert.True(t.IsCosmeticMessage("SendLaneSkinMessage"));
            Assert.True(t.IsCosmeticField("GameServerWelcomeMessage", "avatars"));
            Assert.True(t.IsDeniedType("Assets.Features.Hud.LaneSkinSyncManager"));
            Assert.True(t.IsDeniedMethod("aag.Natives.Lib.Properties.PlayerProperties", "set_Avatar"));
            Assert.False(t.IsCosmeticMessage("SendGameChatMessage"));
        }

        [Fact]
        public void MalformedTableIsRefused() =>
            Assert.ThrowsAny<Exception>(() => CosmeticTable.Parse("messages: {not: a list}\n"));
    }
}
