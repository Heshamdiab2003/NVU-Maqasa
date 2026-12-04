export type Item = {
  id: string;
  name: string;
  description: string;
  price: number;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string | null;
};

export type NewItem = {
  name: string;
  description: string;
  price: number;
};

export type ItemUpdate = NewItem & {
  isActive: boolean;
};
