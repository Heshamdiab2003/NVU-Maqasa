import { PencilSimple, Trash } from "@phosphor-icons/react";
import type { Item } from "../../domain/entities/item";

type ItemCardProps = {
  item: Item;
  onEdit: (item: Item) => void;
  onDelete: (item: Item) => void;
};

const currency = new Intl.NumberFormat("en-US", {
  style: "currency",
  currency: "USD",
});

export function ItemCard({ item, onEdit, onDelete }: ItemCardProps) {
  return (
    <article className="flex flex-col justify-between rounded-2xl border border-paper-deep bg-white/80 p-5 shadow-[0_12px_30px_-24px_rgba(18,33,28,0.6)]">
      <div>
        <div className="mb-3 flex items-start justify-between gap-3">
          <h3 className="font-display text-xl font-medium text-ink">{item.name}</h3>
          <span
            className={`rounded-full px-2.5 py-1 text-xs font-semibold ${
              item.isActive ? "bg-sage/15 text-sage" : "bg-paper-deep text-ink-soft"
            }`}
          >
            {item.isActive ? "Active" : "Archived"}
          </span>
        </div>
        <p className="text-sm leading-6 text-ink-soft">{item.description || "No description yet."}</p>
      </div>
      <div className="mt-6 flex items-center justify-between">
        <p className="font-display text-2xl text-copper">{currency.format(item.price)}</p>
        <div className="flex gap-2">
          <button
            type="button"
            onClick={() => onEdit(item)}
            className="inline-flex size-11 items-center justify-center rounded-lg border border-paper-deep text-ink-soft hover:bg-paper"
            aria-label={`Edit ${item.name}`}
          >
            <PencilSimple size={18} aria-hidden="true" />
          </button>
          <button
            type="button"
            onClick={() => onDelete(item)}
            className="inline-flex size-11 items-center justify-center rounded-lg border border-paper-deep text-copper-deep hover:bg-paper"
            aria-label={`Delete ${item.name}`}
          >
            <Trash size={18} aria-hidden="true" />
          </button>
        </div>
      </div>
    </article>
  );
}
