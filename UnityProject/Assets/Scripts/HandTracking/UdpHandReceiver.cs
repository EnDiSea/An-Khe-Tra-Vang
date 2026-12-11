using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace AnKhe
{
    public sealed class UdpHandReceiver : MonoBehaviour
    {
        private const int Port = 5055;
        private readonly object gate = new();
        private readonly Vector2[] sharedPoints = new Vector2[HandPacket.JointCount];
        private readonly Vector2[] receivePoints = new Vector2[HandPacket.JointCount];
        private readonly byte[] buffer = new byte[4096];
        private UdpClient client;
        private Thread worker;
        private volatile bool running;
        private HandPacket latest;
        private long receivedAt;
        private bool hasNewPacket;
        private bool pendingFlap;
        private string workerError;

        public event Action OnHandFlap;
        public Vector2[] Points { get; } = new Vector2[HandPacket.JointCount];
        public HandPacket Frame { get; private set; }
        public bool Connected { get; private set; }
        public bool Listening => running;
        public bool HasHand => Connected && Frame.Hand;
        public string LastError { get; private set; }

        public void SetListening(bool enabled)
        {
            if (!enabled)
            {
                StopListening();
                return;
            }
            if (running) return;
            StopListening();
            LastError = null;
            client = new UdpClient(AddressFamily.InterNetwork);
            try
            {
                var socket = client.Client;
                socket.ExclusiveAddressUse = true;
                socket.ReceiveTimeout = 200;
                socket.Bind(new IPEndPoint(IPAddress.Loopback, Port));
                running = true;
                worker = new Thread(() => Receive(socket)) { IsBackground = true, Name = "An Khe hand receiver" };
                worker.Start();
            }
            catch (SocketException exception)
            {
                StopListening();
                LastError = exception.Message;
                Debug.LogWarning($"HandTracker could not bind UDP port {Port}: {exception.Message}");
            }
        }

        private void Receive(Socket socket)
        {
            while (running)
            {
                int length;
                try
                {
                    length = socket.Receive(buffer);
                }
                catch (SocketException exception) when (exception.SocketErrorCode is SocketError.TimedOut
                    or SocketError.WouldBlock or SocketError.MessageSize)
                {
                    continue;
                }
                catch (ObjectDisposedException) { break; }
                catch (SocketException exception)
                {
                    if (running)
                    {
                        lock (gate) workerError = exception.Message;
                    }
                    break;
                }

                if (!HandPacket.TryRead(buffer.AsSpan(0, length), receivePoints, out var packet)) continue;
                lock (gate)
                {
                    latest = packet;
                    receivedAt = Stopwatch.GetTimestamp();
                    hasNewPacket = true;
                    pendingFlap |= packet.Flap;
                    if (packet.Hand) Array.Copy(receivePoints, sharedPoints, HandPacket.JointCount);
                }
            }
        }

        private void Update()
        {
            if (!running) return;
            bool flap;
            string error;
            long timestamp;
            lock (gate)
            {
                error = workerError;
                timestamp = receivedAt;
                flap = pendingFlap;
                pendingFlap = false;
                if (hasNewPacket)
                {
                    Frame = latest;
                    if (latest.Hand) Array.Copy(sharedPoints, Points, HandPacket.JointCount);
                    hasNewPacket = false;
                }
            }
            if (error != null)
            {
                StopListening();
                LastError = error;
                Debug.LogWarning($"HandTracker UDP listener stopped: {error}");
                return;
            }
            Connected = timestamp != 0 && Stopwatch.GetTimestamp() - timestamp < Stopwatch.Frequency * 0.45;
            if (Connected && flap) OnHandFlap?.Invoke();
        }

        private void StopListening()
        {
            running = false;
            client?.Close();
            worker?.Join();
            worker = null;
            client = null;
            Connected = false;
            Frame = default;
            receivedAt = 0;
            pendingFlap = hasNewPacket = false;
            workerError = null;
            LastError = null;
        }

        private void OnDisable() => StopListening();
        private void OnApplicationQuit() => StopListening();
        private void OnDestroy() => StopListening();
    }
}
