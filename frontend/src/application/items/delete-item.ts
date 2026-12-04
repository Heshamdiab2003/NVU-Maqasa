import type { ItemRepository } from "../../domain/repositories/item-repository";

export const deleteItem = (repository: ItemRepository) => (id: string) =>
  repository.delete(id);
