<script lang="ts">
    // Keep this true: when the portal stores something new about people, or shows it to someone new, change this page too.
    const contact = "FormulaLSU@gmail.com";
</script>

<svelte:head>
    <title>Privacy | TigerRacing</title>
    <meta name="description" content="What the TigerRacing team portal stores about members, who can see it, and how to have it removed." />
</svelte:head>

<main class="mx-auto max-w-2xl px-6 py-12 leading-relaxed [&_h2]:mt-10 [&_h2]:mb-3 [&_h2]:text-xl [&_h2]:font-semibold [&_li]:mt-2 [&_p]:mt-3 [&_ul]:list-disc [&_ul]:pl-5">
    <a href="/" class="text-sm font-medium underline underline-offset-4">TigerRacing team portal</a>
    <h1 class="mt-6 text-3xl font-semibold">Privacy</h1>
    <p class="text-muted-foreground">Last updated December 27, 2026</p>

    <p>
        This portal is run by LSU Tiger Racing, the Formula SAE team at LSU, for its members. This page says what it stores about you, who can see it, and
        how to have it removed. We don't sell your information or use it for ads, and the portal has no analytics or tracking.
    </p>

    <h2>What we store</h2>
    <ul>
        <li><strong>From Google, when you sign in:</strong> your name, email address and profile picture. We never see your password, and we don't ask for access to your Gmail, Drive or contacts.</li>
        <li><strong>Your member record:</strong> name, email, student ID (89 number), graduation year, shirt size, role, system and subsystem, whether you've paid dues, and whether you've finished hazing training. It comes from you, the team's interest form, or a team admin.</li>
        <li><strong>Your work on the team:</strong> projects and tasks you create, and the ones you're assigned to.</li>
        <li><strong>Activity dates:</strong> the last day you opened the portal and the last time you changed something, so admins can tell who is still active.</li>
        <li><strong>A history of changes:</strong> who changed member records, app access and other important records, with a copy from before and after.</li>
        <li><strong>Server logs:</strong> basic details of each visit, such as the time, page and IP address, used to fix problems and stop abuse.</li>
    </ul>

    <h2>Who can see it</h2>
    <ul>
        <li><strong>You</strong> can see your own record on your Profile page.</li>
        <li><strong>Everyone on the team</strong> can see projects and tasks, with the names and emails of the people on them.</li>
        <li><strong>Leads</strong> can see the records of members in their area, and of new members who haven't been placed yet.</li>
        <li><strong>Admins</strong> can see every member's record.</li>
    </ul>
    <p>
        These companies run the services the portal depends on, and handle the information for us: Supabase (database and sign-in), Google (sign-in), DigitalOcean
        (server) and Cloudflare (network). We don't give it to anyone else unless the law or LSU requires it.
    </p>

    <h2>Cookies</h2>
    <p>The portal uses one set of cookies to keep you signed in and one to remember whether the sidebar is open. It has no advertising or tracking cookies.</p>

    <h2>How long we keep it</h2>
    <p>
        We keep your record while you're on the team. When you graduate, it's archived: you leave the roster, but the record stays. If an admin removes you, the record is
        deleted. Either way, projects and tasks you created stay with the team, and so does the history of changes, which can include copies of your record. None of
        this is deleted on a schedule, but you can ask us to delete it.
    </p>

    <h2>Your choices</h2>
    <p>
        You can change your name, graduation year and shirt size on your Profile page. To see, correct or delete anything else, email
        <a href="mailto:{contact}" class="font-medium underline underline-offset-4">{contact}</a>. You can also remove the portal's access from your
        <a href="https://myaccount.google.com/connections" class="font-medium underline underline-offset-4">Google account</a>.
    </p>

    <h2>Changes to this page</h2>
    <p>If we start storing something new or change who can see it, we'll update this page and the date at the top.</p>
</main>
