import { useEffect, useState } from "react";
import { listChannels, type TestChannel } from "./api";
import { ChatView } from "./chat-view";
import { inLaneOrder, roleNames } from "./roles";
import { useAnnounceWindow, useOpenElsewhere } from "./windows";

// Sofía, the customer of the tests and the docs. Like every number of the seed, it is fictitious.
const SOFIA = "+573000000101";

// ?canal=<test channel>&cliente=<number>: the chats side by side. ?canal=<test channel>&numero=<number>: one chat alone.
const address = new URLSearchParams(location.search);

// A "+" typed in the address arrives as a space.
function phoneInAddress(name: string): string | null {
  return address.get(name)?.replace(/^ /, "+").trim() || null;
}

export function App() {
  const [channels, setChannels] = useState<TestChannel[] | null>(null);
  const [problem, setProblem] = useState<string | null>(null);

  useEffect(() => {
    listChannels().then(setChannels, (error: Error) => setProblem(`${error.message} Revise que la API esté corriendo en Development.`));
  }, []);

  if (problem) {
    return <p className="notice">{problem}</p>;
  }

  if (!channels) {
    return null;
  }

  const channel = channels.find(c => c.channelId === address.get("canal")) ?? channels[0];
  if (!channel) {
    return <p className="notice">No hay negocios de prueba: cárguelos con corepack pnpm db:reset.</p>;
  }

  const phone = phoneInAddress("numero");
  return phone ? (
    <OneChat channel={channel} phone={phone} />
  ) : (
    <AllChats channels={channels} channel={channel} customer={phoneInAddress("cliente") ?? SOFIA} />
  );
}

function AllChats({ channels, channel, customer }: { channels: TestChannel[]; channel: TestChannel; customer: string }) {
  const elsewhere = useOpenElsewhere(channel.channelId);
  const phones = [...new Set([customer, ...inLaneOrder(channel.members).map(member => member.phone)])];

  return (
    <>
      <header className="top">
        <h1 className="title">
          Qinti <span>simulador</span>
        </h1>
        {/* A plain form: the choice goes to the address, so reloading keeps it. */}
        <form className="choose">
          <label className="field">
            Negocio
            <select name="canal" defaultValue={channel.channelId} onChange={event => event.currentTarget.form?.requestSubmit()}>
              {channels.map(c => (
                <option key={c.channelId} value={c.channelId}>
                  {c.businessName}
                </option>
              ))}
            </select>
          </label>
          <label className="field">
            Cliente
            <input name="cliente" defaultValue={customer} inputMode="tel" autoComplete="off" size={16} />
          </label>
          <button type="submit">Abrir</button>
        </form>
      </header>
      <main className="chats">
        {phones.map(phone => (
          <ChatView key={phone} channel={channel} phone={phone} away={elsewhere.has(phone)} onPopOut={() => popOut(channel, phone)} />
        ))}
      </main>
    </>
  );
}

function OneChat({ channel, phone }: { channel: TestChannel; phone: string }) {
  useAnnounceWindow(channel.channelId, phone);
  const member = channel.members.find(m => m.phone === phone);

  useEffect(() => {
    document.title = `Qinti: ${member ? `${member.name}, ${roleNames(member.roles)}` : `cliente ${phone}`}`;
  }, [member, phone]);

  return (
    <>
      {/* The window's title already says Qinti and the actor: the bar keeps to the business and the way back. */}
      <header className="top">
        <span className="business">{channel.businessName}</span>
        <a href={`?${new URLSearchParams({ canal: channel.channelId })}`}>Ver todos los chats</a>
      </header>
      <main className="chats single">
        <ChatView channel={channel} phone={phone} />
      </main>
    </>
  );
}

// One window per number: opening it again brings the same window back.
function popOut(channel: TestChannel, phone: string) {
  window.open(`?${new URLSearchParams({ canal: channel.channelId, numero: phone })}`, `qinti-${phone}`, "popup,width=480,height=860");
}
