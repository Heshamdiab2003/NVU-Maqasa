import type { Item, ItemUpdate, NewItem } from "../../domain/entities/item";
import type { ItemRepository } from "../../domain/repositories/item-repository";
import type { HttpClient } from "../http/http-client";

export class ItemApiRepository implements ItemRepository {
  constructor(private readonly http: HttpClient) {}

  getAll(): Promise<Item[]> {
    return this.http.get<Item[]>("/api/items");
  }

  getById(id: string): Promise<Item> {
    return this.http.get<Item>(`/api/items/${id}`);
  }

  create(item: NewItem): Promise<Item> {
    return this.http.post<Item>("/api/items", item);
  }

  update(id: string, item: ItemUpdate): Promise<Item> {
    return this.http.put<Item>(`/api/items/${id}`, item);
  }

  delete(id: string): Promise<void> {
    return this.http.delete(`/api/items/${id}`);
  }
}
