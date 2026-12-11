using System.Linq;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace AnKhe.Editor
{
    public static partial class VerifyAnKheGame
    {
        private const string NoHand = "{\"hand\":0,\"flap\":0,\"ix\":0.5,\"iy\":0.2,\"mx\":0.5,\"my\":0.2,\"pts\":[]}";

        private static void VerifyHandTracking(ref bool complete)
        {
            complete = false;
            var rig = game.hand.GetComponent<MarionetteRigVisualizer>();
            switch (phase)
            {
                case 6:
                    Require(!game.hand.Listening, "UDP stopped in the start menu");
                    game.startMenu.webcam.onClick.Invoke();
                    Require(game.hand.Listening && game.Mode == ControlMode.WebcamHand, "Webcam starts UDP receiver");
                    string points = string.Join(",", Enumerable.Repeat("[0.5,0.3]", 21));
                    string hand = "{\"hand\":1,\"flap\":1,\"ix\":0.5,\"iy\":0.3,\"mx\":0.6,\"my\":0.3,\"pts\":[" + points + "]}";
                    Send("{\"invalid\":true}");
                    Send(hand);
                    phase++;
                    break;
                case 7:
                    if (!game.hand.HasHand || !rig.IsVisible || birdBody.linearVelocity.y <= 0) return;
                    var crest = rig.transform.Find("Index to Crest").GetComponent<LineRenderer>();
                    var wing = rig.transform.Find("Middle to Wing").GetComponent<LineRenderer>();
                    Require(crest.enabled && wing.enabled, "Both marionette strings");
                    Require((crest.GetPosition(1) - game.bird.Puppet.anchorHead.position).sqrMagnitude < 0.001f,
                        "String attaches to crest");
                    Send(NoHand);
                    phase++;
                    break;
                case 8:
                    if (game.hand.HasHand || rig.IsVisible) return;
                    Require(game.hand.Connected, "No-hand packet preserves connection and hides rig");
                    phase++;
                    break;
                case 9:
                    if (game.State != GameState.GameOver) return;
                    game.ReturnToMenu();
                    Require(!game.hand.Listening, "UDP closed on leaving Webcam mode");
                    game.startMenu.webcam.onClick.Invoke();
                    Require(game.hand.Listening, "UDP port can be reopened");
                    game.hand.enabled = false;
                    Require(!game.hand.Listening, "Disabling the receiver releases the socket");
                    game.hand.enabled = true;
                    game.hand.SetListening(true);
                    Require(game.hand.Listening, "UDP rebinds after receiver teardown");
                    complete = true;
                    break;
            }
        }

        private static void Send(string json)
        {
            using var socket = new UdpClient();
            byte[] data = Encoding.UTF8.GetBytes(json);
            socket.Send(data, data.Length, "127.0.0.1", 5055);
        }
    }
}
