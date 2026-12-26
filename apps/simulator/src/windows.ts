import { useEffect, useState } from "react";

// A chat opened in its own window leaves the side-by-side view. Each open chat keeps a connection to the page's address,
// and a browser keeps at most 6 per address over HTTP/1.1: past that, the page stops answering.
// One channel per window: the news of a window arrive in the order it sent them, also when React mounts twice.
const windows = new BroadcastChannel("qinti-simulator-windows");

type WindowNews = { type: "who" } | { type: "opened" | "closed"; channelId: string; phone: string };

// In the side-by-side view: the numbers of the channel that are open in a window of their own.
export function useOpenElsewhere(channelId: string): ReadonlySet<string> {
  const [phones, setPhones] = useState<ReadonlySet<string>>(new Set());
  useEffect(() => {
    const listen = ({ data }: MessageEvent<WindowNews>) => {
      if (data.type === "who" || data.channelId !== channelId) {
        return;
      }

      setPhones(current => {
        const next = new Set(current);
        if (data.type === "opened") {
          next.add(data.phone);
        } else {
          next.delete(data.phone);
        }

        return next;
      });
    };
    windows.addEventListener("message", listen);
    windows.postMessage({ type: "who" } satisfies WindowNews);
    return () => windows.removeEventListener("message", listen);
  }, [channelId]);
  return phones;
}

// In a chat's own window: tells the side-by-side view that the number is open here, and when the window closes.
export function useAnnounceWindow(channelId: string, phone: string): void {
  useEffect(() => {
    const tell = (type: "opened" | "closed") => windows.postMessage({ type, channelId, phone } satisfies WindowNews);
    const closed = () => tell("closed");
    const answer = ({ data }: MessageEvent<WindowNews>) => {
      if (data.type === "who") {
        tell("opened");
      }
    };
    windows.addEventListener("message", answer);
    window.addEventListener("pagehide", closed);
    tell("opened");
    return () => {
      windows.removeEventListener("message", answer);
      window.removeEventListener("pagehide", closed);
      closed();
    };
  }, [channelId, phone]);
}
