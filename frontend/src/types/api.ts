export type UserRole = 'Exporter' | 'Buyer' | 'Bank' | 'Admin';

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
