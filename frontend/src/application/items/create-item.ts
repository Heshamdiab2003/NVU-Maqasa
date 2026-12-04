import type { NewItem } from "../../domain/entities/item";
import type { ItemRepository } from "../../domain/repositories/item-repository";

export const createItem = (repository: ItemRepository) => (item: NewItem) =>
  repository.create(item);
