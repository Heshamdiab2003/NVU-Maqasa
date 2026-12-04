import { useCallback, useEffect, useState } from "react";
import type { Item, ItemUpdate, NewItem } from "../../domain/entities/item";
import type { Dependencies } from "../app/dependencies";

export function useItems(deps: Dependencies) {
  const [items, setItems] = useState<Item[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const refresh = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setItems(await deps.getItems());
    } catch {
      setError("Could not reach the Maqasa API. Start the backend on http://localhost:5198.");
    } finally {
      setLoading(false);
    }
  }, [deps]);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  const add = async (item: NewItem) => {
    const created = await deps.createItem(item);
    setItems((current) => [created, ...current]);
  };

  const save = async (id: string, item: ItemUpdate) => {
    const updated = await deps.updateItem(id, item);
    setItems((current) => current.map((entry) => (entry.id === id ? updated : entry)));
  };

  const remove = async (id: string) => {
    await deps.deleteItem(id);
    setItems((current) => current.filter((entry) => entry.id !== id));
  };

  return { items, loading, error, refresh, add, save, remove };
}
