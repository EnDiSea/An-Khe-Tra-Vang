import argparse
import json
import math
import os
from pathlib import Path
import shutil
import socket
import sys
import tempfile
import threading
import time
from contextlib import contextmanager, nullcontext


DESTINATION = ("127.0.0.1", 5055)
PACKET_INTERVAL = 1 / 30
FLICK_THRESHOLD = 0.032
FLICK_COOLDOWN = 0.20
NO_HAND = dict(hand=0, flap=0, ix=0.5, iy=0.2, mx=0.5, my=0.2, pts=[])


class FlickDetector:
    def __init__(self):
        self.previous_y = None
        self.last_flap = -math.inf

    def packet(self, points, now):
        if not points:
            self.previous_y = None
            return NO_HAND

        ix, iy = points[8]
        mx, my = points[12]
        average_y = (iy + my) / 2
        flap = (
            self.previous_y is not None
            and self.previous_y - average_y > FLICK_THRESHOLD
            and now - self.last_flap >= FLICK_COOLDOWN
        )
        self.previous_y = average_y
        if flap:
            self.last_flap = now
        return dict(hand=1, flap=int(flap), ix=ix, iy=iy, mx=mx, my=my, pts=points)


def simulation(frame):
    if frame % 240 >= 180:
        return None
    x = 0.5 + 0.18 * math.sin(frame / 55)
    y = 0.65 - 0.14 * (1 - (frame % 21) / 21)
    points = [(x, y + 0.18)]
    for offset, length in [(-0.12, 0.12), (-0.064, 0.27), (0, 0.31), (0.062, 0.25), (0.12, 0.18)]:
        points.extend((round(x + offset * (0.55 + joint * 0.12), 4), round(y + 0.12 - length * joint / 4, 4))
                      for joint in range(1, 5))
    return points


@contextmanager
def open_hands(mp):
    from mediapipe.python import solution_base

    original = solution_base.__file__
    package = Path(original).resolve().parents[1]
    # The legacy native graph loader uses narrow paths on Windows.
    needs_ascii_path = sys.platform == "win32" and not str(package).isascii()
    temporary = tempfile.TemporaryDirectory(prefix="ankhe-hands-") if needs_ascii_path else nullcontext(None)
    with temporary as directory:
        if directory is not None:
            if not directory.isascii():
                raise RuntimeError("MediaPipe needs an ASCII-only TEMP directory on Windows.")
            modules = Path(directory, "mediapipe", "modules")
            for name in ("hand_landmark", "palm_detection"):
                shutil.copytree(package / "modules" / name, modules / name)
            solution_base.__file__ = str(modules.parent / "python" / "solution_base.py")
        try:
            hands = mp.solutions.hands.Hands(static_image_mode=False, max_num_hands=1,
                                            model_complexity=0, min_detection_confidence=0.6,
                                            min_tracking_confidence=0.5)
        finally:
            solution_base.__file__ = original
        with hands:
            yield hands


def stream(sock, args):
    cv2 = mp = camera = None
    if not args.test_sim:
        import cv2
        import mediapipe as mp

    detector = FlickDetector()
    frame = 0
    failed_reads = 0
    stopping = threading.Event()
    if args.parent_pipe:
        def wait_for_parent():
            try:
                os.read(sys.stdin.fileno(), 1)
            finally:
                stopping.set()

        threading.Thread(target=wait_for_parent, daemon=True).start()
    try:
        if cv2 is not None:
            camera = cv2.VideoCapture(args.camera)
            if not camera.isOpened() and sys.platform == "win32":
                camera.release()
                camera = cv2.VideoCapture(args.camera, cv2.CAP_DSHOW)
            if not camera.isOpened():
                raise RuntimeError(f"Cannot open webcam {args.camera}.")
            camera.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
            camera.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
            camera.set(cv2.CAP_PROP_FPS, 30)
        with (open_hands(mp) if camera is not None else nullcontext(None)) as hands:
            start = time.monotonic()
            while not stopping.is_set() and (not args.duration or time.monotonic() - start < args.duration):
                tick = time.monotonic()
                points = simulation(frame) if args.test_sim else None
                if camera is not None:
                    success, image = camera.read()
                    failed_reads = 0 if success else failed_reads + 1
                    if failed_reads >= 30:
                        raise RuntimeError("Webcam stopped delivering frames.")
                    if success:
                        image = cv2.flip(image, 1)
                        result = hands.process(cv2.cvtColor(image, cv2.COLOR_BGR2RGB))
                        if result.multi_hand_landmarks:
                            hand = result.multi_hand_landmarks[0]
                            points = [(round(point.x, 4), round(point.y, 4)) for point in hand.landmark]
                            if args.preview:
                                mp.solutions.drawing_utils.draw_landmarks(image, hand, mp.solutions.hands.HAND_CONNECTIONS)
                        if args.preview:
                            cv2.imshow("An Khe - Hand Tracker", image)
                            if cv2.waitKey(1) & 0xFF in (27, ord("q")):
                                break

                packet = detector.packet(points, time.monotonic())
                sock.sendto(json.dumps(packet, separators=(",", ":")).encode("utf-8"), DESTINATION)
                frame += 1
                stopping.wait(max(0, PACKET_INTERVAL - (time.monotonic() - tick)))
    finally:
        if camera is not None:
            camera.release()
        if cv2 is not None and args.preview:
            cv2.destroyAllWindows()
        sock.sendto(json.dumps(NO_HAND, separators=(",", ":")).encode("utf-8"), DESTINATION)


def main():
    parser = argparse.ArgumentParser(description="Send hand landmarks and flicks to the local Unity game.")
    parser.add_argument("--test-sim", action="store_true", help="Generate landmarks without a webcam or dependencies.")
    parser.add_argument("--preview", action="store_true", help="Show the mirrored webcam and its landmarks.")
    parser.add_argument("--camera", type=int, default=0, help="OpenCV webcam index, default 0.")
    parser.add_argument("--duration", type=float, default=0, help="Stop after this many seconds, useful for testing.")
    parser.add_argument("--parent-pipe", action="store_true", help=argparse.SUPPRESS)
    args = parser.parse_args()
    if args.duration < 0:
        parser.error("--duration must be nonnegative")
    try:
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
            stream(sock, args)
    except KeyboardInterrupt:
        pass
    except (ImportError, OSError, RuntimeError) as error:
        print(f"Hand tracker: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
