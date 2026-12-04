import type { Item, ItemUpdate, NewItem } from "../entities/item";

export interface ItemRepository {
  getAll(): Promise<Item[]>;
  getById(id: string): Promise<Item>;
  create(item: NewItem): Promise<Item>;
  update(id: string, item: ItemUpdate): Promise<Item>;
  delete(id: string): Promise<void>;
}
