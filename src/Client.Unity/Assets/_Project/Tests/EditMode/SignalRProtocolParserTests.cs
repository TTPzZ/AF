using System;
using AF.Client.Network;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using NUnit.Framework;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class SignalRProtocolParserTests
    {
        [Test]
        public void Parser_ValidatesHandshake_AndHandlesErrorHandshake()
        {
            Assert.AreEqual("{\"protocol\":\"json\",\"version\":1}\u001e", SignalRProtocolParser.HandshakePayload);

            var parser = new SignalRProtocolParser();
            var errFrames = parser.FeedText("{\"error\":\"Unauthorized\"}\u001e");
            Assert.AreEqual(1, errFrames.Count);
            Assert.IsTrue(errFrames[0].IsHandshake);
            Assert.AreEqual("Unauthorized", errFrames[0].HandshakeError);
            Assert.IsFalse(parser.HandshakeCompleted);

            var okFrames = parser.FeedText("{}\u001e");
            Assert.AreEqual(1, okFrames.Count);
            Assert.IsTrue(okFrames[0].IsHandshake);
            Assert.IsNull(okFrames[0].HandshakeError);
            Assert.IsTrue(parser.HandshakeCompleted);
        }

        [Test]
        public void Parser_AccumulatesPartialChunks_AndSplitsMultipleMessagesPerPacket()
        {
            var parser = new SignalRProtocolParser();
            parser.FeedText("{}\u001e");

            var lobby = new LobbyDto
            {
                Id = Guid.NewGuid(),
                Name = "ChunkedLobby",
                MaxPlayers = 4,
                Status = LobbyStatus.Waiting
            };

            string msg1 = "{\"type\":1,\"target\":\"LobbyUpdated\",\"arguments\":[" + AFJsonSettings.Serialize(lobby) + "]}\u001e";
            string msg2 = "{\"type\":6}\u001e";
            string msg3 = "{\"type\":3,\"invocationId\":\"7\"}\u001e";
            string combined = msg1 + msg2 + msg3;

            int split = 15;
            var firstPart = parser.FeedText(combined.Substring(0, split));
            Assert.AreEqual(0, firstPart.Count);

            var rest = parser.FeedText(combined.Substring(split));
            Assert.AreEqual(3, rest.Count);
            Assert.AreEqual(SignalRMessageType.Invocation, rest[0].MessageType);
            Assert.AreEqual("LobbyUpdated", rest[0].Target);
            Assert.AreEqual(SignalRMessageType.Ping, rest[1].MessageType);
            Assert.AreEqual(SignalRMessageType.Completion, rest[2].MessageType);
            Assert.AreEqual("7", rest[2].InvocationId);
        }

        [Test]
        public void SignalRWebSocketClient_DispatchesAllFourHubEventsAndCloseToMainThreadQueue()
        {
            var go = new GameObject("SignalRTestClient");
            try
            {
                var client = go.AddComponent<SignalRWebSocketClient>();
                LobbyDto gotLobby = null;
                HomesteadNotificationDto gotHomestead = null;
                TradeSessionDto gotTrade = null;
                EscrowContractDto gotEscrow = null;
                string gotDisconnect = null;

                client.LobbyUpdated += d => gotLobby = d;
                client.HomesteadEvent += d => gotHomestead = d;
                client.TradeUpdated += d => gotTrade = d;
                client.EscrowUpdated += d => gotEscrow = d;
                client.Disconnected += err => gotDisconnect = err;

                var parser = new SignalRProtocolParser();
                parser.FeedText("{}\u001e");

                var now = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
                string packet =
                    "{\"type\":1,\"target\":\"LobbyUpdated\",\"arguments\":[" + AFJsonSettings.Serialize(new LobbyDto { Id = Guid.NewGuid(), Name = "L1", Status = LobbyStatus.Waiting, CreatedAtUtc = now }) + "]}\u001e" +
                    "{\"type\":1,\"target\":\"HomesteadEvent\",\"arguments\":[" + AFJsonSettings.Serialize(new HomesteadNotificationDto { OwnerPlayerId = Guid.NewGuid(), Action = "Steal", PlotIndex = 2, ItemId = "seed_wheat", OccurredAtUtc = now }) + "]}\u001e" +
                    "{\"type\":1,\"target\":\"TradeUpdated\",\"arguments\":[" + AFJsonSettings.Serialize(new TradeSessionDto { Id = Guid.NewGuid(), Status = TradeStatus.Pending, CreatedAtUtc = now }) + "]}\u001e" +
                    "{\"type\":1,\"target\":\"EscrowUpdated\",\"arguments\":[" + AFJsonSettings.Serialize(new EscrowContractDto { Id = Guid.NewGuid(), RecipeId = "recipe_iron_blade", Status = EscrowStatus.Open, CreatedAtUtc = now }) + "]}\u001e" +
                    "{\"type\":7,\"error\":\"Server shutdown\"}\u001e";

                var frames = parser.FeedText(packet);
                Assert.AreEqual(5, frames.Count);

                foreach (var frame in frames)
                {
                    client.HandleParsedFrame(frame);
                }

                // Events should not fire until main-thread queue is drained
                Assert.IsNull(gotLobby);

                client.DrainMainThreadQueue();

                Assert.IsNotNull(gotLobby);
                Assert.AreEqual("L1", gotLobby.Name);
                Assert.IsNotNull(gotHomestead);
                Assert.AreEqual("Steal", gotHomestead.Action);
                Assert.AreEqual("seed_wheat", gotHomestead.ItemId);
                Assert.IsNotNull(gotTrade);
                Assert.AreEqual(TradeStatus.Pending, gotTrade.Status);
                Assert.IsNotNull(gotEscrow);
                Assert.AreEqual("recipe_iron_blade", gotEscrow.RecipeId);
                Assert.AreEqual("Server shutdown", gotDisconnect);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
