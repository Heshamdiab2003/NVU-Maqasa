import type { ItemRepository } from "../../domain/repositories/item-repository";

export const getItems = (repository: ItemRepository) => () => repository.getAll();
