export type UserRole = 'Exporter' | 'Buyer' | 'Bank' | 'Admin';
export type OrderStatus = 'Pending' | 'InProduction' | 'Shipped' | 'Delivered';

export interface UserProfileDto {
  id: string;
  first_name: string | null;
  last_name: string | null;
  address: string | null;
  user_id: string;
}

export interface UserDto {
  id: string;
  name: string;
  email: string;
  role: UserRole;
  UserProfile: UserProfileDto | null;
}

export interface BuyerDto {
  id: string;
  user_id: string | null;
  name: string;
  country: string;
  email: string;
  contact_person: string | null;
}

export interface ExportOrderDto {
  id: string;
  order_number: string;
  buyer_id: string;
  buyer_name: string;
  product_description: string;
  quantity: number;
  total_amount: number;
  order_date: string;
  status: OrderStatus;
}
