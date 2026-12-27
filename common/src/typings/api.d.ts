import type {
    OrderStatus,
    ProjectPriority,
    ProjectStatus,
    ProjectTaskPriority,
    Role,
    ShirtSize,
    Subsystem,
    System
} from "../config/enums.ts";

interface Pagination {
    /**
     * The number of entries to limit a page to.
     * May or may not be respected by the API.
     */
    limit?: number;
    /**
     * The page number.
     */
    page: number;
}

/**
 * Typings for the internal member portal API.
 * These should be kept in sync whenever either the API is updated.
 */
export namespace TRAPI {
    interface User {
        /**
         * Internal UUID.
         */
        id: string;
        /**
         * The user's full name.
         */
        name: string;
        /**
         * The user's institutional email.
         */
        email: string;
        /**
         * The user's avatar.
         */
        avatar: string;
        /**
         * The user's permission level.
         */
        role: Role;
        /**
         * The student's instution-issued ID number (89 #).
         */
        sid: number;
        /**
         * The system of which the {@link subsystem} belongs to.
         * Null until an admin places them (people imported from the interest form).
         */
        system: System | null;
        /**
         * The primary subsystem the user is a part of. Null when {@link system} is.
         */
        subsystem: Subsystem | null;
        /**
         * The user's expected graduation date.
         */
        gradYear: number;
        /**
         * The user's shirt size.
         */
        shirtSize: ShirtSize;
        /**
         * Whether the user has submitted a hazing prevention
         * proof-of-completion certificate to club administration.
         */
        hazingStatus: boolean;
        /**
         * Whether the user has paid their membership fees.
         */
        feeStatus: boolean;
        /**
         * Lets a Member create projects. Leads and admins can by role.
         */
        canCreateProjects: boolean;
        /** Last time they opened the portal, to within a day. Null if they never have. */
        lastSeenAt: string | null;
        /** Last time they changed a project, task, order, or the season. Null if they never have. */
        lastContributedAt: string | null;
        /**
         * How much they use the portal, worked out by the API (`UserDetailDto`). "Viewing only" is a prompt to ask
         * them, not proof: work done away from the portal doesn't show here.
         */
        activity: "Active" | "Viewing only" | "Inactive";
        /** When they left the team. Null for current members. */
        archivedAt?: string | null;
        /**
         * Timestamp at which the user was created.
         */
        createdAt: string;
        /**
         * Timestamp at which the user was last updated.
         */
        updatedAt: string;
    }

    interface Order {
        /**
         * Internal UUID.
         */
        id: string;
        /**
         * The ID of the order. Follows the format `TR{year}-{serial ID}`.
         */
        orderId: string;
        /**
         * The ID of the user who requested the order.
         */
        requesterId: string;
        /**
         * The name of the order.
         */
        name: string;
        /**
         * The subsystem the order is for.
         */
        subsystem: Subsystem;
        /**
         * Details regarding the individual who created the order request.
         * Note: This is **not** the person who placed the order itself on a vendor website!
         */
        requester: {
            /**
             * The full name of the user who requested the order.
             */
            displayName: string;
            /**
             * The subsystem the requester belongs to.
             */
            subsystem: Subsystem | null;
        };
        /**
         * The current status of the order.
         * Tracks anything from pending review to delivered.
         */
        status: OrderStatus;
        /**
         * The reviews that the order has received.
         * For an order to be approved, it must receive 3 accepted approvals.
         * There can only be a maximum of three reviews per order.
         *
         * If any individual denies the order, the requester will need to create
         * a new order and go through the review process once again.
         */
        reviews: OrderReview[];
        /**
         * The date by which the order should be placed.
         */
        deadline: string;
        /**
         * The total value of the order.
         */
        price: number;
        /**
         * The total number of parts in the order.
         */
        length: number;
        /**
         * A list of parts in the order.
         */
        items: OrderItem[];
        /**
         * Optional notes added to the order.
         */
        notes?: string;
        /**
         * Timestamp at which the order was created.
         */
        createdAt: string;
        /**
         * Timestamp at which the order was last updated.
         */
        updatedAt: string;
    }

    interface OrderItem {
        /**
         * Internal UUID.
         */
        id: string;
        /**
         * The name of the part.
         */
        name: string;
        /**
         * The manufacturer part number.
         */
        partNumber: string;
        /**
         * The supplier for the item.
         */
        supplier: string;
        /**
         * The product URL of the item.
         */
        url: string;
        /**
         * The quantity of the item.
         */
        quantity: number;
        /**
         * The individual price of the item.
         */
        price: number;
    }

    interface OrderReview {
        /**
         * The ID of the user reviewing the order.
         */
        userId: string;
        /**
         * The reviewer's full name.
         */
        name: string;
        /**
         * Whether the user approved or denied the order.
         */
        value: boolean;
        /**
         * The date at which the review was made.
         */
        createdAt: string;
    }

    interface Project {
        id: number;
        /** Null once the creator is removed from the team. */
        authorId: string | null;
        title: string;
        description?: string;
        subsystem: Subsystem;
        priority: ProjectPriority;
        status: ProjectStatus;
        /**
         * Whether the project counts toward the season roadmap.
         */
        onRoadmap: boolean;

        startDate: string;
        deadline: string;

        columns: ProjectColumn[];
        users: ProjectUser[];

        createdAt: string;
        updatedAt: string;
    }

    interface ProjectColumn {
        id: string;
        projectId: number;
        title: string;
        color: number;

        tasks: ProjectTask[];
    }

    interface ProjectTask {
        id: string;
        projectId: number;
        columnId: string;
        /** Null once the creator is removed from the team. */
        authorId: string | null;
        /**
         * Who the task is assigned to. Expect `avatar` to be an empty string.
         */
        assignees: ProjectUser[];

        title: string;
        description?: string;
        priority: ProjectTaskPriority;
        completed: boolean;
        deadline?: string;

        createdAt: string;
        updatedAt: string;
    }

    /**
     * An open task assigned to the signed-in member, shown on Home. `project` is the project's title.
     */
    interface MyTask extends Pick<ProjectTask, "id" | "title" | "projectId" | "deadline"> {
        project: string;
    }

    type ProjectUser = Pick<User, "id" | "name" | "email" | "avatar">;

    /**
     * The current season: the frame of the roadmap. Leads and admins edit it. Dates are ISO (YYYY-MM-DD).
     */
    interface Season {
        id: string;
        name: string;
        competition: { name: string; date: string };
        /**
         * Phases in date order, e.g. Design, Manufacturing. End dates are inclusive.
         */
        phases: Array<{ name: string; summary: string; start: string; end: string }>;
        /**
         * Team-wide dated checkpoints, e.g. "Critical design review", in date order.
         */
        milestones: Array<{ title: string; date: string; done: boolean }>;
    }

    /**
     * What starting a new season would do, shown before a Superadmin confirms it.
     */
    interface RolloverPreview {
        /**
         * Why it can't run now, or null if it can.
         */
        blocked: string | null;
        /**
         * Members who graduate this season and will be archived.
         */
        graduates: Array<Pick<User, "id" | "name" | "role" | "gradYear">>;
        /**
         * How many remaining members get dues and hazing certificate reset.
         */
        resetCount: number;
        /**
         * The season that will start.
         */
        next: Season;
    }
}
