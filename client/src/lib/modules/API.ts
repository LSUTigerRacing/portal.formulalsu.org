// oxlint-disable typescript/explicit-function-return-type
import { browser, dev } from "$app/environment";
import { env } from "$env/dynamic/public";
import { cookieDomain } from "$lib/auth";
import { sampleMe } from "$lib/sample";
import { createBrowserClient } from "@supabase/ssr";
import axios, { Axios, mergeConfig, type AxiosRequestConfig, type AxiosResponse } from "axios";

import type { TRAPI } from "@/common/typings/api.ts";

// Request bodies. These mirror the API's DTOs.
type CreateOrderBody = Pick<TRAPI.Order, "name" | "subsystem" | "deadline"> &
    Partial<Pick<TRAPI.Order, "notes" | "items">>;

type UpdateOrderBody = Partial<Pick<TRAPI.Order, "name" | "subsystem" | "deadline" | "notes" | "status">>;

type CreateProjectBody = Pick<TRAPI.Project, "title" | "subsystem" | "startDate" | "deadline"> &
    Partial<Pick<TRAPI.Project, "description" | "priority" | "status" | "onRoadmap">> & {
        /** Emails of everyone on the project. The creator is added to a new one either way. */
        members?: string[];
    };

type ProjectColumnBody = Pick<TRAPI.ProjectColumn, "title" | "color">;

type CreateProjectTaskBody = Pick<TRAPI.ProjectTask, "title"> &
    Partial<Pick<TRAPI.ProjectTask, "description" | "priority" | "deadline">> & {
        /** Member IDs. */
        assignees?: string[];
    };

type UpdateProjectTaskBody = Partial<
    Pick<TRAPI.ProjectTask, "title" | "description" | "deadline" | "priority" | "completed" | "columnId">
> & {
    /** Removes the due date (leaving `deadline` out keeps it). */
    clearDeadline?: boolean;
    /** Member IDs, replacing who was assigned. */
    assignees?: string[];
};

type CreateUserBody = Pick<TRAPI.User, "name" | "email" | "role" | "sid" | "system" | "subsystem" | "gradYear"> &
    Partial<Pick<TRAPI.User, "hazingStatus" | "feeStatus" | "shirtSize" | "canCreateProjects">>;

export type ImportMember = Pick<TRAPI.User, "name" | "email" | "sid" | "gradYear">;

export interface ImportResult {
    added: number;
    /** Emails that already have a member record. */
    existing: string[];
    /** Emails of archived members, who are only restored one at a time. */
    archived: string[];
}

type UpdateUserBody = Partial<
    Pick<
        TRAPI.User,
        | "name"
        | "email"
        | "role"
        | "sid"
        | "system"
        | "subsystem"
        | "gradYear"
        | "shirtSize"
        | "hazingStatus"
        | "feeStatus"
        | "canCreateProjects"
    >
>;

type FetchProjectsResponse = Array<
    Pick<TRAPI.Project, "id" | "title" | "subsystem" | "priority" | "status" | "deadline" | "onRoadmap" | "users"> & {
        progress: number;
    }
>;

// Reads the same shared sign-in cookie as the server and keeps the token fresh between page loads.
const supabase =
    browser && env.PUBLIC_SUPABASE_URL && env.PUBLIC_SUPABASE_PUBLISHABLE_KEY
        ? createBrowserClient(env.PUBLIC_SUPABASE_URL, env.PUBLIC_SUPABASE_PUBLISHABLE_KEY, {
              cookieOptions: { domain: cookieDomain(location.hostname) }
          })
        : null;

/**
 * Interface to interact with the TigerRacing API.
 */
export class API extends Axios {
    constructor() {
        // The bare Axios constructor skips axios's defaults (JSON transforms, status validation), so merge them in.
        super(
            mergeConfig(axios.defaults as AxiosRequestConfig, {
                baseURL: "/api",
                withCredentials: true,
                validateStatus: status => status >= 200 && status < 400
            })
        );

        // The API refuses requests without a valid sign-in token.
        this.interceptors.request.use(async config => {
            const token = (await supabase?.auth.getSession())?.data.session?.access_token;
            if (token) config.headers.Authorization = `Bearer ${token}`;
            // With sign-in off, tells `bun dev:local` who "View as" picked. The API itself ignores it.
            else if (dev && !supabase) config.headers["x-dev-as"] = sampleMe.email;
            return config;
        });
    }

    /**
     * Fetch all orders.
     */
    fetchOrders = async () => await this.get<Array<Omit<TRAPI.Order, "items" | "notes">>>("/orders/list");

    /**
     * Fetch a specific order.
     * @param id The order ID.
     */
    fetchOrder = async (id: TRAPI.Order["id"]) => await this.get<TRAPI.Order>(`/orders/fetch?id=${id}`);

    /**
     * Create an order.
     * @param data Order creation data.
     */
    createOrder = async (data: CreateOrderBody) =>
        await this.post<boolean, AxiosResponse<boolean>, CreateOrderBody>("/orders/create", data);

    /**
     * Update an order.
     * @param id The order ID.
     * @param data Data to upsert.
     */
    updateOrder = async (id: TRAPI.Order["id"], data: UpdateOrderBody) =>
        await this.patch<boolean, AxiosResponse<boolean>, UpdateOrderBody>(`/orders/update?id=${id}`, data);

    /**
     * Review an order.
     * @param id The order ID.
     * @param data Whether the order was approved or denied.
     * @todo Check if we need update / deletion of reviews, as we don't delete orders anyway.
     */
    createOrderReview = async (id: TRAPI.Order["id"], data: TRAPI.OrderReview["value"]) =>
        await this.post<boolean, AxiosResponse<boolean>, TRAPI.OrderReview["value"]>(`/orders/review?id=${id}`, data);

    /**
     * Fetch all projects.
     */
    fetchProjects = async () => await this.get<FetchProjectsResponse>("/projects/list");

    /**
     * Fetch a specific project.
     * @param id The project ID.
     */
    fetchProject = async (id: TRAPI.Project["id"]) => await this.get<TRAPI.Project>(`/projects/fetch?id=${id}`);

    /**
     * Create a project.
     * @param data Project creation data.
     */
    createProject = async (data: CreateProjectBody) =>
        await this.post<boolean, AxiosResponse<boolean>, CreateProjectBody>("/projects/create", data);

    /**
     * Update a given project.
     * @param id The project ID.
     * @param data Data to upsert.
     */
    updateProject = async (id: TRAPI.Project["id"], data: Partial<CreateProjectBody>) =>
        await this.patch<boolean, AxiosResponse<boolean>, Partial<CreateProjectBody>>(
            `/projects/update?id=${id}`,
            data
        );

    /**
     * Delete a project.
     * @param id The project ID.
     */
    deleteProject = async (id: TRAPI.Project["id"]) => await this.delete<boolean>(`/projects/delete?id=${id}`);

    /**
     * Fetch all columns in a project.
     * @param projectId The project ID.
     */
    fetchProjectColumns = async (projectId: TRAPI.Project["id"]) =>
        await this.get<Array<Omit<TRAPI.ProjectColumn, "tasks">>>(`/projects/columns/list?projectId=${projectId}`);

    /**
     * Create a project column.
     * @param projectId The project ID.
     * @param data Column creation data.
     */
    createProjectColumn = async (projectId: TRAPI.Project["id"], data: ProjectColumnBody) =>
        await this.post<boolean, AxiosResponse<boolean>, ProjectColumnBody>(
            `/projects/columns/create?projectId=${projectId}`,
            data
        );

    /**
     * Update a project column.
     * @param id The column ID.
     * @param data Data to upsert.
     */
    updateProjectColumn = async (id: TRAPI.ProjectColumn["id"], data: ProjectColumnBody) =>
        await this.patch<boolean, AxiosResponse<boolean>, ProjectColumnBody>(`/projects/columns/update?id=${id}`, data);

    /**
     * Delete a project column.
     * @param id The column ID.
     */
    deleteProjectColumn = async (id: TRAPI.ProjectColumn["id"]) =>
        await this.delete<boolean>(`/projects/columns/delete?id=${id}`);

    /**
     * Fetch all tasks in a project column.
     * @param columnId The column ID.
     */
    fetchProjectTasks = async (columnId: TRAPI.ProjectColumn["id"]) =>
        await this.get<TRAPI.ProjectTask[]>(`/projects/columns/tasks/list?columnId=${columnId}`);

    /**
     * Fetch the signed-in member's open tasks, across projects.
     */
    fetchMyTasks = async () => await this.get<TRAPI.MyTask[]>("/projects/columns/tasks/mine");

    /**
     * Create a project task.
     * @param projectId The project ID.
     * @param columnId The ID of the column to create the task in.
     * @param data Task creation data.
     */
    createProjectTask = async (
        projectId: TRAPI.Project["id"],
        columnId: TRAPI.ProjectColumn["id"],
        data: CreateProjectTaskBody
    ) =>
        await this.post<boolean, AxiosResponse<boolean>, CreateProjectTaskBody>(
            `/projects/columns/tasks/create?projectId=${projectId}&columnId=${columnId}`,
            data
        );

    /**
     * Update a given project task.
     * @param id The task ID.
     * @param data Data to upsert.
     */
    updateProjectTask = async (id: TRAPI.ProjectTask["id"], data: UpdateProjectTaskBody) =>
        await this.patch<boolean, AxiosResponse<boolean>, UpdateProjectTaskBody>(
            `/projects/columns/tasks/update?id=${id}`,
            data
        );

    /**
     * Delete a project task.
     * @param id The task ID.
     */
    deleteProjectTask = async (id: TRAPI.ProjectTask["id"]) =>
        await this.delete<boolean>(`/projects/columns/tasks/delete?id=${id}`);

    /**
     * Fetch the current season (the roadmap's phases, milestones and competition).
     */
    fetchSeason = async () => await this.get<TRAPI.Season>("/season/fetch");

    /**
     * Replace the season's details. Leads and admins only.
     * @param season The whole season; its `id` picks the row.
     */
    updateSeason = async (season: TRAPI.Season) =>
        await this.patch<boolean, AxiosResponse<boolean>, TRAPI.Season>(`/season/update?id=${season.id}`, season);

    /**
     * What starting a new season would do. Superadmins only.
     */
    fetchRolloverPreview = async () => await this.get<TRAPI.RolloverPreview>("/season/rollover/preview");

    /**
     * Archive the current season and start the next. Superadmins only, after the season's competition.
     */
    rollOverSeason = async () => await this.post<boolean>("/season/rollover");

    /**
     * Fetch all users.
     */
    fetchUsers = async () => await this.get<TRAPI.User[]>("/users/list");

    /**
     * Fetch a specific user's information.
     * @param id The user's ID.
     */
    fetchUser = async (id: TRAPI.User["id"]) => await this.get<TRAPI.User>(`/users/fetch?id=${id}`);

    /**
     * Fetch the signed-in member's own record.
     */
    fetchMe = async () => await this.get<TRAPI.User>("/users/me");

    /**
     * Create a user.
     * @param data User creation data.
     */
    createUser = async (data: CreateUserBody) =>
        await this.post<boolean, AxiosResponse<boolean>, CreateUserBody>("/users/create", data);

    /**
     * The archived member with this email, or "" if there's none (the API answers 204).
     */
    fetchArchivedUser = async (email: string) =>
        await this.get<TRAPI.User | "">("/users/archived", { params: { email } });

    /**
     * Put the archived member with this email back on the team, with these details.
     */
    restoreUser = async (data: CreateUserBody) =>
        await this.post<boolean, AxiosResponse<boolean>, CreateUserBody>("/users/restore", data);

    /**
     * Add everyone in a sign-up spreadsheet who isn't on the team yet.
     */
    importUsers = async (people: ImportMember[]) =>
        await this.post<ImportResult, AxiosResponse<ImportResult>, ImportMember[]>("/users/import", people);

    /**
     * Archive members the API marks Inactive or Viewing only. It skips anyone who has become active since.
     */
    archiveInactive = async (ids: string[]) =>
        await this.post<void, AxiosResponse<void>, string[]>("/users/archive-inactive", ids);

    /**
     * Keep these members: their activity isn't marked again for 60 days.
     */
    keepUsers = async (ids: string[]) => await this.post<void, AxiosResponse<void>, string[]>("/users/keep", ids);

    /**
     * Update a user.
     * @param id The user ID.
     * @param data Data to upsert.
     */
    updateUser = async (id: TRAPI.User["id"], data: UpdateUserBody) =>
        await this.patch<boolean, AxiosResponse<boolean>, UpdateUserBody>(`/users/update?id=${id}`, data);

    /**
     * Delete a user.
     * @param id The user ID.
     */
    deleteUser = async (id: TRAPI.User["id"]) => await this.delete<boolean>(`/users/delete?id=${id}`);
}

export const api = new API();
