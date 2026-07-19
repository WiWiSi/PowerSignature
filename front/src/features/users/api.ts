import {http} from "@/shared/api/http.ts";

export type UserRegisterDto = {
    id: string;
    lastName: string ;
    firstName: string;
    surname: string | null;
    code: string;
    roleName: string;
    workshopSection: string[] | null;
    lastLoginAt: string;
    lastActivityAt: string;
    status: string;
};
export type ListWorkshopSection = {
    workshop: string;
    sections: (string | null)[] | null;
};

export type Roles = {
    id: string;
    code: string;
    name: string;
}

export type UserBindingDto = {
    workshopName: string;
    sectionNames: string[];
};

export type CreateUserDto = {
    login: string;
    password: string;
    firstName: string;
    lastName: string;
    surname: string | null;
    roleCode: string;
    bindings: UserBindingDto[] | null;
};

export type UserMutationResponse = {
    success: boolean;
    message: string;
    userId?: string;
};

export type UpdateUserActiveDto = {
    isActive: boolean;
};

export async function getUserRegister() {
    const { data } = await http.get<UserRegisterDto[]>("/api/user-register");
    return data;
}
export async function getListWorkshopSection() {
    const { data } = await http.get<ListWorkshopSection[]>("/api/list-workshop-section");
    return data;
}
export async function getRoles(){
    const { data } = await http.get<Roles[]>("/api/roles");
    return data;
}

export type UpdateUserDto = {
    firstName: string;
    lastName: string;
    surname: string | null;
    roleCode: string;
    bindings: UserBindingDto[] | null;
};

export async function createUser(payload: CreateUserDto) {
    const { data } = await http.post<UserMutationResponse>("/api/users", payload);
    return data;
}

export async function updateUser(id: string, payload: UpdateUserDto) {
    const { data } = await http.put<UserMutationResponse>(`/api/users/${id}`, payload);
    return data;
}

export async function updateUserActive(id: string, payload: UpdateUserActiveDto) {
    const { data } = await http.patch<UserMutationResponse>(`/api/users/${id}/active`, payload);
    return data;
}

export const parseBackendTs = (value?: string | null): Date | null => {
    if (!value) return null;

    const normalized = value
        .replace(/(\.\d{3})\d+/, "$1") // 775813 -> 775 (до миллисекунд)
        .replace("+00:00", "Z");       // явный UTC

    const d = new Date(normalized);
    return Number.isNaN(d.getTime()) ? null : d;
};
