import type { ItemUpdate } from "../../domain/entities/item";
import type { ItemRepository } from "../../domain/repositories/item-repository";

export const updateItem = (repository: ItemRepository) => (id: string, item: ItemUpdate) =>
  repository.update(id, item);
