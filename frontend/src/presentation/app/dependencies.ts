import { createItem } from "../../application/items/create-item";
import { deleteItem } from "../../application/items/delete-item";
import { getItems } from "../../application/items/get-items";
import { updateItem } from "../../application/items/update-item";
import { HttpClient } from "../../infrastructure/http/http-client";
import { ItemApiRepository } from "../../infrastructure/repositories/item-api-repository";

const apiBaseUrl = import.meta.env.VITE_API_URL ?? "";
const http = new HttpClient(apiBaseUrl);
const itemRepository = new ItemApiRepository(http);

export const dependencies = {
  getItems: getItems(itemRepository),
  createItem: createItem(itemRepository),
  updateItem: updateItem(itemRepository),
  deleteItem: deleteItem(itemRepository),
};

export type Dependencies = typeof dependencies;
