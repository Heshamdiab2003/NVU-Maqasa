import { useState, type FormEvent } from "react";
import type { Item, NewItem } from "../../domain/entities/item";

type ItemFormProps = {
  initial?: Item | null;
  submitLabel: string;
  onSubmit: (values: NewItem & { isActive: boolean }) => Promise<void>;
  onCancel?: () => void;
};

export function ItemForm({ initial, submitLabel, onSubmit, onCancel }: ItemFormProps) {
  const [name, setName] = useState(initial?.name ?? "");
  const [description, setDescription] = useState(initial?.description ?? "");
  const [price, setPrice] = useState(initial ? String(initial.price) : "");
  const [isActive, setIsActive] = useState(initial?.isActive ?? true);
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError(null);

    if (!name.trim()) {
      setError("Name is required.");
      return;
    }

    const parsedPrice = Number(price);
    if (Number.isNaN(parsedPrice) || parsedPrice < 0) {
      setError("Price must be zero or greater.");
      return;
    }

    setPending(true);
    try {
      await onSubmit({
        name: name.trim(),
        description: description.trim(),
        price: parsedPrice,
        isActive,
      });
      if (!initial) {
        setName("");
        setDescription("");
        setPrice("");
        setIsActive(true);
      }
    } catch {
      setError("The catalog could not save this item.");
    } finally {
      setPending(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="grid gap-4" noValidate>
      <div className="grid gap-2">
        <label htmlFor="item-name" className="text-sm font-medium text-ink-soft">
          Name
        </label>
        <input
          id="item-name"
          name="name"
          value={name}
          onChange={(event) => setName(event.target.value)}
          className="h-11 rounded-lg border border-paper-deep bg-white px-3 text-ink outline-none ring-copper/30 focus:ring-2"
          maxLength={120}
          required
        />
      </div>
      <div className="grid gap-2">
        <label htmlFor="item-description" className="text-sm font-medium text-ink-soft">
          Description
        </label>
        <textarea
          id="item-description"
          name="description"
          value={description}
          onChange={(event) => setDescription(event.target.value)}
          className="min-h-24 rounded-lg border border-paper-deep bg-white px-3 py-2 text-ink outline-none ring-copper/30 focus:ring-2"
          maxLength={1000}
        />
      </div>
      <div className="grid gap-2 sm:grid-cols-[1fr_auto] sm:items-end">
        <div className="grid gap-2">
          <label htmlFor="item-price" className="text-sm font-medium text-ink-soft">
            Price
          </label>
          <input
            id="item-price"
            name="price"
            type="number"
            min="0"
            step="0.01"
            value={price}
            onChange={(event) => setPrice(event.target.value)}
            className="h-11 rounded-lg border border-paper-deep bg-white px-3 text-ink outline-none ring-copper/30 focus:ring-2"
            required
          />
        </div>
        <label className="flex h-11 items-center gap-2 text-sm text-ink-soft">
          <input
            type="checkbox"
            checked={isActive}
            onChange={(event) => setIsActive(event.target.checked)}
            className="size-4 accent-copper"
          />
          Active in catalog
        </label>
      </div>
      {error ? (
        <p role="alert" className="text-sm text-copper-deep">
          {error}
        </p>
      ) : null}
      <div className="flex flex-wrap gap-3">
        <button
          type="submit"
          disabled={pending}
          className="inline-flex h-11 min-w-32 items-center justify-center rounded-lg bg-ink px-4 text-sm font-semibold text-paper transition-colors hover:bg-ink-soft disabled:opacity-60"
        >
          {pending ? "Saving…" : submitLabel}
        </button>
        {onCancel ? (
          <button
            type="button"
            onClick={onCancel}
            className="inline-flex h-11 items-center justify-center rounded-lg border border-paper-deep px-4 text-sm font-medium text-ink-soft hover:bg-paper-deep"
          >
            Cancel
          </button>
        ) : null}
      </div>
    </form>
  );
}
