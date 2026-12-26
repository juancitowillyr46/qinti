import { useCallback, useEffect, useState } from "react";
import { listMessages, readOutbound, sendMessage, streamUrl, type ChatMessage, type Outgoing } from "./api";

// While Qinti answers, the history says when each message was answered: with the model on a CPU, it can take a minute.
const POLL_MS = 1500;

// With the API down, Vite answers the stream with an error, and after an error the browser does not try again by itself.
const RETRY_MS = 3000;

// The API sends the stream's headers with its first message, so the browser's "open" does not say when the stream
// started: a message published between reading the history and that start shows up when the history is read again.
const SETTLE_MS = 2000;

// An error of this page, drawn among the messages where it happened.
export interface Note {
  id: string;
  direction: "NOTE";
  text: string;
  createdAt: string;
}

export type ChatLine = ChatMessage | Note;

export interface ChatState {
  lines: ChatLine[];
  busy: boolean;
  problem: string | null;
  send: (message: Outgoing) => Promise<boolean>;
}

// One phone: its messages, live from the stream and checked against the history. A chat open in another window is not
// active here: it keeps what it drew, but holds no connection.
export function useChat(channelId: string, phone: string, active: boolean): ChatState {
  const [lines, setLines] = useState<ChatLine[]>([]);
  const [pending, setPending] = useState<ReadonlySet<string>>(new Set());
  const [problem, setProblem] = useState<string | null>(null);
  const busy = pending.size > 0;

  const add = useCallback((incoming: ChatLine[]) => setLines(current => merge(current, incoming)), []);

  const refresh = useCallback(async () => {
    try {
      const messages = await listMessages({ channelId, phone });
      add(messages);
      setPending(current => answered(current, messages));
      setProblem(null);
    } catch (error) {
      setProblem((error as Error).message);
    }
  }, [channelId, phone, add]);

  // On each connection, the stream and then the history, read twice.
  useEffect(() => {
    if (!active) {
      return undefined;
    }

    let source: EventSource | undefined;
    let retry = 0;
    let settle = 0;
    const connect = () => {
      source = new EventSource(streamUrl({ channelId, phone }));
      source.addEventListener("message", event => {
        add([readOutbound(event.data)]);
        void refresh();
      });
      source.addEventListener("error", () => {
        if (source?.readyState === EventSource.CLOSED) {
          window.clearTimeout(settle);
          retry = window.setTimeout(connect, RETRY_MS);
        }
      });
      void refresh();
      settle = window.setTimeout(() => void refresh(), SETTLE_MS);
    };

    connect();
    return () => {
      window.clearTimeout(retry);
      window.clearTimeout(settle);
      source?.close();
    };
  }, [active, channelId, phone, add, refresh]);

  useEffect(() => {
    if (!active || !busy) {
      return undefined;
    }

    const timer = window.setInterval(() => void refresh(), POLL_MS);
    return () => window.clearInterval(timer);
  }, [active, busy, refresh]);

  const send = useCallback(
    async (message: Outgoing) => {
      // The time before sending: the API saves the message after it, and its answers later still.
      const sentAt = new Date().toISOString();
      try {
        const id = await sendMessage({ channelId, phone }, message);
        add([{ id, direction: "IN", kind: message.type, text: message.text, buttons: null, list: null, status: "PENDING", createdAt: sentAt }]);
        setPending(current => new Set(current).add(id));
        void refresh();
        return true;
      } catch (error) {
        add([{ id: crypto.randomUUID(), direction: "NOTE", text: `No se envió: ${(error as Error).message}`, createdAt: new Date().toISOString() }]);
        return false;
      }
    },
    [channelId, phone, add, refresh],
  );

  return { lines, busy, problem, send };
}

function merge(current: ChatLine[], incoming: ChatLine[]): ChatLine[] {
  const known = new Set(current.map(line => line.id));
  const added = incoming.filter(line => !known.has(line.id));
  return added.length === 0 ? current : [...current, ...added].sort(byTime);
}

// The order of the history: by time, then by id.
function byTime(a: ChatLine, b: ChatLine): number {
  return Date.parse(a.createdAt) - Date.parse(b.createdAt) || (a.id < b.id ? -1 : a.id > b.id ? 1 : 0);
}

function answered(pending: ReadonlySet<string>, messages: ChatMessage[]): ReadonlySet<string> {
  const next = new Set(pending);
  for (const message of messages.filter(m => m.direction === "IN")) {
    if (message.status === "PENDING") {
      next.add(message.id);
    } else {
      next.delete(message.id);
    }
  }

  return next;
}
