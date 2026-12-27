import { canSeeMember, canSeeOrder } from "$lib/permissions";

import type { TRAPI } from "@/common/typings/api.ts";
/**
 * Sample data for local development.
 *
 * The API has no database credentials on a dev machine, so pages fall back to this data in dev
 * and show a "Sample data" badge. In production a failed request is a real error and is rethrown.
 * Delete entries here once the matching endpoint returns real data.
 */
import type { AxiosResponse } from "axios";

import {
    OrderStatus,
    ProjectPriority,
    ProjectStatus,
    ProjectTaskPriority,
    Role,
    ShirtSize,
    Subsystem,
    System
} from "@/common/config/enums.ts";

/**
 * Await an API call; in dev, use `fallback` if it fails.
 */
export async function orSample<T>(
    request: Promise<AxiosResponse<T>>,
    fallback: T
): Promise<{ data: T; sample: boolean }> {
    try {
        return { data: (await request).data, sample: false };
    } catch (err) {
        if (!import.meta.env.DEV) throw err;
        return { data: fallback, sample: true };
    }
}

const stamp = "2026-12-01T12:00:00Z";

function user(
    id: string,
    name: string,
    system: System | null,
    subsystem: Subsystem | null,
    gradYear: number,
    extra: Partial<TRAPI.User> = {}
): TRAPI.User {
    return {
        id,
        name,
        email: `${name.split(" ")[0]!.toLowerCase()}@lsu.edu`,
        avatar: "",
        role: Role.Member,
        sid: 890000000 + Number(id),
        system,
        subsystem,
        gradYear,
        shirtSize: ShirtSize.M,
        hazingStatus: true,
        feeStatus: true,
        canCreateProjects: false,
        lastSeenAt: stamp,
        lastContributedAt: stamp,
        activity: "Active",
        createdAt: stamp,
        updatedAt: stamp,
        ...extra
    };
}

const quiet: Partial<TRAPI.User> = {
    feeStatus: false,
    hazingStatus: false,
    lastContributedAt: null,
    createdAt: "2026-09-02T12:00:00Z"
};

export const sampleUsers: TRAPI.User[] = [
    user("1", "Avery Thibodeaux", System.Powertrain, Subsystem.Battery, 2027, {
        role: Role.Superadmin,
        feeStatus: false
    }),
    user("2", "Marcus Landry", System.Chassis, Subsystem.Suspension, 2028),
    user("3", "Priya Nair", System.Software, Subsystem.Embedded, 2027, { role: Role.SystemLead }),
    user("4", "Diego Ramos", System.Chassis, Subsystem.Frame, 2029, { feeStatus: false }),
    user("5", "Hannah Broussard", System.Business, Subsystem.Finance, 2027, { role: Role.Admin }),
    user("6", "Tyler Nguyen", System.Powertrain, Subsystem.TractiveSystem, 2028, { hazingStatus: false }),
    user("7", "Olivia Guidry", System.Chassis, Subsystem.Aerodynamics, 2028, { canCreateProjects: true }),
    user("8", "Sam Okafor", System.Software, Subsystem.Data, 2029, { feeStatus: false, hazingStatus: false }),
    user("9", "Leah Fontenot", System.Chassis, Subsystem.Brakes, 2027, { role: Role.SubsystemLead }),
    user("10", "Ethan Cormier", System.Powertrain, Subsystem.LowVoltage, 2028),
    user("11", "Grace Mouton", System.Business, Subsystem.PublicRelations, 2029),
    user("12", "Noah Hebert", System.Chassis, Subsystem.Ergonomics, 2028),
    user("13", "Caleb Dugas", System.Business, Subsystem.Finance, 2028),
    // From the interest form: never came, came once, and visits without doing anything.
    user("14", "Jules Mercier", null, null, 2030, { ...quiet, lastSeenAt: null, activity: "Inactive" }),
    user("15", "Nadia Haddad", null, null, 2029, {
        ...quiet,
        lastSeenAt: "2026-09-12T12:00:00Z",
        activity: "Inactive"
    }),
    user("16", "Owen Castille", System.Software, Subsystem.App, 2029, { ...quiet, activity: "Viewing only" })
];

/** Where the "View as" menu (`DevIdentity.svelte`) keeps the sample member you picked. */
export const IDENTITY_KEY = "dev-identity";

/** Who you are in sample mode: the member picked in "View as", else the Superadmin. Read once, so switching reloads the page. */
export const sampleMe =
    (import.meta.env.DEV && !import.meta.env.SSR
        ? sampleUsers.find(u => u.id === localStorage.getItem(IDENTITY_KEY))
        : undefined) ?? sampleUsers[0]!;

/** The members `sampleMe` may see, filtered as the API does. */
export const sampleRoster = sampleUsers.filter(u => canSeeMember(sampleMe, u));

function order(
    n: number,
    name: string,
    subsystem: Subsystem,
    requester: TRAPI.User,
    status: OrderStatus,
    reviews: boolean[],
    deadline: string,
    items: Array<Omit<TRAPI.OrderItem, "id">>,
    notes?: string
): TRAPI.Order {
    return {
        id: `o${n}`,
        orderId: `TR26-${String(n).padStart(3, "0")}`,
        requesterId: requester.id,
        requester: { displayName: requester.name, subsystem: requester.subsystem },
        name,
        subsystem,
        status,
        reviews: reviews.map((value, i) => ({
            userId: sampleUsers[i + 4]!.id,
            name: sampleUsers[i + 4]!.name,
            value,
            createdAt: stamp
        })),
        deadline,
        price: items.reduce((sum, item) => sum + item.price * item.quantity, 0),
        length: items.length,
        items: items.map((item, i) => ({ ...item, id: `o${n}i${i}` })),
        notes,
        createdAt: stamp,
        updatedAt: stamp
    };
}

const [avery, marcus, priya, diego, , tyler, olivia, sam, leah] = sampleUsers as [
    TRAPI.User,
    TRAPI.User,
    TRAPI.User,
    TRAPI.User,
    TRAPI.User,
    TRAPI.User,
    TRAPI.User,
    TRAPI.User,
    TRAPI.User
];

export const sampleOrders: TRAPI.Order[] = [
    order(
        14,
        "Accumulator cell tabs",
        Subsystem.Battery,
        avery,
        OrderStatus.Pending,
        [true],
        "2026-12-19",
        [
            {
                name: "Nickel strip 0.15mm",
                partNumber: "NS-015-10M",
                supplier: "Battery Hookup",
                url: "https://example.com",
                quantity: 4,
                price: 38.5
            },
            {
                name: "Kapton tape 1in",
                partNumber: "KT-1IN",
                supplier: "McMaster-Carr",
                url: "https://example.com",
                quantity: 2,
                price: 21.1
            }
        ],
        "Needed before the Dec 20 accumulator milestone."
    ),
    order(13, "Upright bearings", Subsystem.Suspension, marcus, OrderStatus.Pending, [], "2026-12-22", [
        {
            name: "Angular contact bearing 7206",
            partNumber: "7206-BEP",
            supplier: "SKF",
            url: "https://example.com",
            quantity: 8,
            price: 46.0
        }
    ]),
    order(12, "CAN transceivers", Subsystem.Embedded, priya, OrderStatus.Approved, [true, true, true], "2026-12-18", [
        {
            name: "TJA1051 transceiver",
            partNumber: "TJA1051T/3",
            supplier: "Digi-Key",
            url: "https://example.com",
            quantity: 20,
            price: 1.12
        },
        {
            name: "120Ω termination resistor",
            partNumber: "RC0805-120R",
            supplier: "Digi-Key",
            url: "https://example.com",
            quantity: 50,
            price: 0.1
        }
    ]),
    order(11, "4130 tube stock", Subsystem.Frame, diego, OrderStatus.Delivering, [true, true, true], "2026-12-10", [
        {
            name: "4130 tube 1.0 x 0.065",
            partNumber: "4130-100-065",
            supplier: "Aircraft Spruce",
            url: "https://example.com",
            quantity: 6,
            price: 89.0
        }
    ]),
    order(
        10,
        "Motor controller fuses",
        Subsystem.TractiveSystem,
        tyler,
        OrderStatus.Denied,
        [true, false],
        "2026-12-08",
        [
            {
                name: "EV fuse 400A",
                partNumber: "EV400",
                supplier: "Mouser",
                url: "https://example.com",
                quantity: 2,
                price: 112.0
            }
        ],
        "Denied: rating doesn't match the accumulator spec. Resubmit with 350A."
    ),
    order(
        9,
        "Carbon prepreg",
        Subsystem.Aerodynamics,
        olivia,
        OrderStatus.Delivered,
        [true, true, true],
        "2026-11-30",
        [
            {
                name: "Prepreg 2x2 twill, 5yd",
                partNumber: "PP-2X2-5",
                supplier: "Rock West",
                url: "https://example.com",
                quantity: 1,
                price: 640.0
            }
        ]
    ),
    order(8, "Telemetry radio", Subsystem.Data, sam, OrderStatus.Claimed, [true, true, true], "2026-11-20", [
        {
            name: "900MHz radio pair",
            partNumber: "RFD900X",
            supplier: "RFDesign",
            url: "https://example.com",
            quantity: 1,
            price: 289.0
        }
    ]),
    order(7, "Brake caliper seals", Subsystem.Brakes, leah, OrderStatus.Pending, [true, true], "2026-12-27", [
        {
            name: "Caliper seal kit",
            partNumber: "WIL-SK-120",
            supplier: "Wilwood",
            url: "https://example.com",
            quantity: 4,
            price: 18.95
        }
    ])
];

/** The orders `sampleMe` may see, filtered as the API does. */
export const sampleVisibleOrders = sampleOrders.filter(o => canSeeOrder(sampleMe, o));

/** Emails as project members, for forms in sample mode. Addresses that aren't in the sample roster show as typed. */
export const sampleMembers = (emails: string[]): TRAPI.ProjectUser[] =>
    emails.map(email => {
        const { id, name } = sampleUsers.find(u => u.email === email) ?? { id: email, name: email };
        return { id, name, email, avatar: "" };
    });

/** `progress` is a percentage (0-100), matching the projects list endpoint. */
export const sampleProjects = [
    {
        id: 1,
        title: "Accumulator",
        subsystem: Subsystem.Battery,
        priority: ProjectPriority.High,
        status: ProjectStatus.Active,
        deadline: "2026-12-20",
        onRoadmap: true,
        progress: 62,
        users: [avery, tyler]
    },
    {
        id: 2,
        title: "Front uprights",
        subsystem: Subsystem.Suspension,
        priority: ProjectPriority.High,
        status: ProjectStatus.Active,
        deadline: "2027-01-10",
        onRoadmap: true,
        progress: 40,
        users: [marcus, leah]
    },
    {
        id: 3,
        title: "VCU firmware",
        subsystem: Subsystem.Embedded,
        priority: ProjectPriority.Medium,
        status: ProjectStatus.Active,
        deadline: "2027-01-25",
        onRoadmap: true,
        progress: 30,
        users: [priya, sam]
    },
    {
        id: 4,
        title: "Rear wing",
        subsystem: Subsystem.Aerodynamics,
        priority: ProjectPriority.Medium,
        status: ProjectStatus.OnHold,
        deadline: "2027-02-15",
        onRoadmap: true,
        progress: 15,
        users: [olivia]
    },
    {
        id: 5,
        title: "Frame jig",
        subsystem: Subsystem.Frame,
        priority: ProjectPriority.Low,
        status: ProjectStatus.Completed,
        deadline: "2026-11-01",
        onRoadmap: true,
        progress: 100,
        users: [diego]
    },
    {
        id: 6,
        title: "Sponsor deck",
        subsystem: Subsystem.PublicRelations,
        priority: ProjectPriority.Low,
        status: ProjectStatus.Draft,
        deadline: "2027-01-15",
        onRoadmap: false,
        progress: 0,
        users: []
    }
].map(project => ({
    ...project,
    users: project.users.map(({ id, name, email, avatar }) => ({ id, name, email, avatar }))
}));

function task(
    id: string,
    columnId: string,
    title: string,
    priority: ProjectTaskPriority,
    assignees: TRAPI.User[],
    deadline?: string,
    completed = false
): TRAPI.ProjectTask {
    return {
        id,
        projectId: 1,
        columnId,
        authorId: avery.id,
        assignees: assignees.map(({ id, name, email, avatar }) => ({ id, name, email, avatar })),
        title,
        priority,
        completed,
        deadline,
        createdAt: stamp,
        updatedAt: stamp
    };
}

export const sampleColumns: TRAPI.ProjectColumn[] = [
    {
        id: "todo",
        projectId: 1,
        title: "To do",
        color: 0x8b8494,
        tasks: [
            task("t1", "todo", "Spot-weld module 4", ProjectTaskPriority.High, [avery], "2026-12-17"),
            task("t2", "todo", "Print busbar insulators", ProjectTaskPriority.Medium, [tyler]),
            task("t3", "todo", "Write AMS fault test plan", ProjectTaskPriority.Low, [])
        ]
    },
    {
        id: "doing",
        projectId: 1,
        title: "In progress",
        color: 0xc99a06,
        tasks: [
            task("t4", "doing", "Wire cell voltage taps", ProjectTaskPriority.High, [avery, tyler], "2026-12-18"),
            task("t5", "doing", "Thermistor placement drawing", ProjectTaskPriority.Medium, [avery])
        ]
    },
    {
        id: "review",
        projectId: 1,
        title: "In review",
        color: 0x4b1d8a,
        tasks: [task("t6", "review", "Segment enclosure CAD", ProjectTaskPriority.Medium, [tyler], "2026-12-16")]
    },
    {
        id: "done",
        projectId: 1,
        title: "Done",
        color: 0x2e8b57,
        tasks: [
            task("t7", "done", "Cell capacity sort", ProjectTaskPriority.Medium, [avery], undefined, true),
            task("t8", "done", "Order nickel strip", ProjectTaskPriority.Low, [avery], undefined, true)
        ]
    }
];

/** `sampleMe`'s open tasks. Only the first sample project has a board. */
export const sampleMyTasks: TRAPI.MyTask[] = sampleColumns
    .flatMap(column => column.tasks)
    .filter(t => !t.completed && t.assignees.some(a => a.id === sampleMe.id))
    .map(({ id, title, projectId, deadline }) => ({
        id,
        title,
        projectId,
        deadline,
        project: sampleProjects[0]!.title
    }));

export const sampleSeason: TRAPI.Season = {
    id: "season-1",
    name: "2026–27 season",
    competition: { name: "FSAE Michigan EV", date: "2027-05-12" },
    phases: [
        {
            name: "Design",
            summary: "Concepts, CAD, and design reviews for every subsystem.",
            start: "2026-06-01",
            end: "2026-09-30"
        },
        {
            name: "Manufacturing",
            summary: "Order parts, machine, weld, and lay up the car.",
            start: "2026-10-01",
            end: "2027-01-31"
        },
        { name: "Testing", summary: "Shakedown, tuning, and driver practice.", start: "2027-02-01", end: "2027-04-30" },
        {
            name: "Competition",
            summary: "Static events, dynamic events, and endurance.",
            start: "2027-05-01",
            end: "2027-05-16"
        }
    ],
    milestones: [
        { title: "Concept freeze", date: "2026-07-15", done: true },
        { title: "Preliminary design review", date: "2026-08-20", done: true },
        { title: "Critical design review", date: "2026-09-25", done: true },
        { title: "Frame welded", date: "2026-11-15", done: true },
        { title: "Accumulator built", date: "2026-12-20", done: false },
        { title: "Rolling chassis", date: "2027-01-25", done: false },
        { title: "First drive", date: "2027-02-10", done: false },
        { title: "Endurance simulation", date: "2027-03-28", done: false },
        { title: "Tech inspection dry run", date: "2027-04-20", done: false }
    ]
};

/** What rollover would do with the sample roster: the class of 2027 graduates after May 2027's competition. */
export const sampleRolloverPreview: TRAPI.RolloverPreview = {
    blocked: null,
    graduates: sampleUsers
        .filter(u => u.gradYear <= 2027)
        .map(({ id, name, role, gradYear }) => ({ id, name, role, gradYear })),
    resetCount: sampleUsers.filter(u => u.gradYear > 2027).length,
    next: {
        id: "season-2",
        name: "2027–28 season",
        competition: { name: "FSAE Michigan EV", date: "2028-05-12" },
        phases: sampleSeason.phases.map(p => ({
            ...p,
            start: `${Number(p.start.slice(0, 4)) + 1}${p.start.slice(4)}`,
            end: `${Number(p.end.slice(0, 4)) + 1}${p.end.slice(4)}`
        })),
        milestones: []
    }
};
