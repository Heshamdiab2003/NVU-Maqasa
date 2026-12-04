import { Scissors } from "@phosphor-icons/react";
import { useState } from "react";
import type { Item } from "../../domain/entities/item";
import { dependencies } from "../app/dependencies";
import { ItemCard } from "../components/ItemCard";
import { ItemForm } from "../components/ItemForm";
import { useItems } from "../hooks/use-items";

export function ItemsPage() {
  const { items, loading, error, add, save, remove } = useItems(dependencies);
  const [editing, setEditing] = useState<Item | null>(null);

  return (
    <div className="mx-auto min-h-screen max-w-6xl px-6 py-10">
      <header className="mb-10 flex flex-col gap-4 border-b border-paper-deep pb-8 md:flex-row md:items-end md:justify-between">
        <div>
          <p className="mb-2 inline-flex items-center gap-2 text-sm font-semibold tracking-[0.18em] text-copper uppercase">
            <Scissors size={16} aria-hidden="true" />
            Maqasa
          </p>
          <h1 className="font-display text-4xl text-ink md:text-5xl">Workshop catalog</h1>
          <p className="mt-3 max-w-xl text-base leading-7 text-ink-soft">
            A clean-architecture sample: React talks only to use cases, use cases talk to a repository, and the
            repository talks to the .NET API.
          </p>
        </div>
        <p className="text-sm text-sage">{items.length} items in stock ledger</p>
      </header>

      <div className="grid gap-8 lg:grid-cols-[minmax(0,360px)_1fr]">
        <section className="rounded-2xl border border-paper-deep bg-white p-6">
          <h2 className="font-display text-2xl text-ink">{editing ? "Edit item" : "Add item"}</h2>
          <p className="mt-2 mb-6 text-sm text-ink-soft">
            Names stay short. Price cannot be negative. Domain rules live in the .NET Domain project.
          </p>
          <div>
            <ItemForm
              key={editing?.id ?? "create"}
              initial={editing}
              submitLabel={editing ? "Update item" : "Add to catalog"}
              onCancel={editing ? () => setEditing(null) : undefined}
              onSubmit={async (values) => {
                if (editing) {
                  await save(editing.id, values);
                  setEditing(null);
                  return;
                }
                await add(values);
              }}
            />
          </div>
        </section>

        <section aria-live="polite">
          {loading ? <p className="text-ink-soft">Loading catalog…</p> : null}
          {error ? (
            <p role="alert" className="rounded-xl border border-copper/30 bg-white p-4 text-copper-deep">
              {error}
            </p>
          ) : null}
          {!loading && !error && items.length === 0 ? (
            <p className="text-ink-soft">No items yet. Add the first pair of shears.</p>
          ) : null}
          <div className="grid gap-4 md:grid-cols-2">
            {items.map((item) => (
              <ItemCard
                key={item.id}
                item={item}
                onEdit={setEditing}
                onDelete={(entry) => void remove(entry.id)}
              />
            ))}
          </div>
        </section>
      </div>
    </div>
  );
}
