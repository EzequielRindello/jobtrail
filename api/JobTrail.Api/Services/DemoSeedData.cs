using JobTrail.Api.Models;

namespace JobTrail.Api.Services;

// Content of the demo account: a junior full-stack developer (C#/.NET and React/TypeScript) who has been
// looking for a job for about seven weeks (45 applications: 5 saved, 40 applied). Everything here is made up: companies, people, links (reserved
// example.com/.org/.net domains) and emails. DemoSeedService turns it into database rows.
//
// Dates are not fixed: each step says how many days ago it happened, so the demo never looks old.
// Every step is at least 1 day ago (never in the future) and between 13:00 and 21:00 UTC, which is the same
// calendar day from Argentina (UTC-3) to the US west coast (UTC-8). Applied dates are at most 49 days ago,
// so all of them fall inside the statistics chart of the last 8 weeks, whatever day of the week it is.
public static class DemoSeedData
{
    #region Models

    // One stage change: the application reached this stage this many days ago, at this UTC time.
    public record Step(ApplicationStage Stage, int DaysAgo, int Hour, int Minute);

    public class DemoApplication
    {
        public required string Title { get; init; }
        public required string Company { get; init; }
        public string? Location { get; init; }
        public string? Url { get; init; }
        public string? Description { get; init; }
        public string? SalaryRange { get; init; }
        public string? ContactName { get; init; }
        public string? ContactEmail { get; init; }
        public string? ResumeVersion { get; init; }
        public string? Notes { get; init; }

        // Follow-up reminder, in days from the day the demo user is created (negative = already overdue).
        public int? FollowUpInDays { get; init; }

        // In order. The first one is when it was saved, the last one is the stage it is in now.
        public required Step[] Steps { get; init; }
    }

    #endregion

    #region Skills

    public static readonly string[] Skills =
    [
        "C#", ".NET", "ASP.NET Core", "React", "TypeScript", "JavaScript", "SQL", "Git",
    ];

    #endregion

    #region Applications

    public static readonly DemoApplication[] Applications =
    [
        // ---------- Saved: found, not applied yet ----------
        new()
        {
            Title = "Junior Software Engineer (.NET)",
            Company = "Silverbirch Robotics",
            Location = "Pittsburgh, PA (Hybrid)",
            Url = "https://careers.example.com/silverbirch-robotics/junior-software-engineer-dotnet",
            Notes = "Apply before Friday. Ask about the mentoring program for new graduates.",
            Steps = [new(ApplicationStage.Saved, 2, 15, 12)],
            Description = """
                About the role
                Silverbirch Robotics builds the software that plans routes for warehouse robots. You will join the fleet tools team and help us ship the web portal our customers use to watch their robots in real time.

                What you will do
                - Build and maintain APIs in C# and ASP.NET Core.
                - Write SQL queries and help design new tables.
                - Add small features to our React dashboard together with the frontend team.
                - Review pull requests and keep our Git history clean.

                What we are looking for
                - A degree in computer science or a similar field, or equivalent experience.
                - Some experience with .NET from school, an internship or personal projects.
                - Curiosity and clear written communication.

                Nice to have
                - Docker for local development.
                - Basic Linux command line.

                Benefits
                - Paid mentorship program during your first year.
                - Health, dental and vision insurance.
                - Two hybrid days per week in our Pittsburgh office.
                """,
        },
        new()
        {
            Title = "Frontend Developer (React)",
            Company = "Marigold Travel",
            Location = "Remote (US)",
            Url = "https://jobs.example.org/marigold-travel/frontend-developer-react",
            SalaryRange = "$75,000 - $90,000",
            Steps = [new(ApplicationStage.Saved, 4, 18, 40)],
            Description = """
                About us
                Marigold Travel helps families plan trips without spending hours comparing tabs. Our booking site is used by more than two million travelers each year.

                The role
                We are looking for a frontend developer to own parts of our booking flow, from search results to checkout.

                Responsibilities
                - Build accessible pages with React and TypeScript.
                - Turn designs from Figma into reusable components.
                - Write clean HTML and CSS that works on every screen size.
                - Cover new components with unit tests in Jest.

                Requirements
                - Two or more years of professional JavaScript experience.
                - Comfortable with Git and code reviews.
                - Care for accessibility and performance.

                What we offer
                - Fully remote within the US.
                - Yearly travel credit for you and your family.
                - Learning budget of $1,500 per year.
                """,
        },
        new()
        {
            Title = "Full Stack Developer",
            Company = "Pinecrest Media",
            Location = "Remote (Americas)",
            Url = "https://example.net/careers/pinecrest-media/full-stack-developer",
            Steps = [new(ApplicationStage.Saved, 6, 14, 5)],
        },

        // ---------- Applied: waiting for an answer ----------
        new()
        {
            Title = "Backend Developer (C#/.NET)",
            Company = "Brightwater Commerce",
            Location = "Austin, TX (Hybrid)",
            Url = "https://careers.example.com/brightwater-commerce/backend-developer",
            SalaryRange = "$80,000 - $95,000",
            ContactName = "Maya Thornton",
            ContactEmail = "maya.thornton@example.com",
            ResumeVersion = "Backend focus v2",
            Notes = "Maya replied on LinkedIn and said the team reviews applications every Monday.",
            FollowUpInDays = -1,
            Steps =
            [
                new(ApplicationStage.Saved, 12, 16, 30),
                new(ApplicationStage.Applied, 10, 14, 15),
            ],
            Description = """
                Who we are
                Brightwater Commerce runs online stores for more than 3,000 small businesses. Our order platform processes about a million orders every day.

                What you will work on
                - New endpoints for the order and payment services, written in C# on .NET 8.
                - Web APIs with ASP.NET Core and data access with Entity Framework.
                - Reports and tuning for our SQL Server databases.
                - Moving our older services to Azure.

                What you bring
                - One or two years of experience building APIs.
                - Good SQL skills: joins, indexes and reading query plans.
                - Experience working with Git in a team.

                Nice to have
                - Docker.

                Benefits
                - Hybrid schedule, three days in our Austin office.
                - 401(k) with company match.
                - 20 days of paid time off.
                """,
        },
        new()
        {
            Title = "Software Engineer, Web Platform",
            Company = "Orchard Lane Learning",
            Location = "Remote (US)",
            Url = "https://jobs.example.org/orchard-lane-learning/software-engineer-web-platform",
            ResumeVersion = "Full stack v3",
            Steps = [new(ApplicationStage.Applied, 8, 19, 20)],
            Description = """
                About Orchard Lane Learning
                We make online courses for high school students and the tools their teachers use to follow their progress.

                The team
                The Web Platform team owns the student site and the shared services behind it.

                What you will do
                - Build features end to end with TypeScript, React and Node.js.
                - Design GraphQL queries and keep them fast.
                - Work with PostgreSQL and help plan database changes.
                - Improve our CI/CD pipelines and deploys on AWS.

                You might be a fit if
                - You have shipped a web application that real users depend on.
                - You use Git every day and like small, focused pull requests.
                - You enjoy working closely with designers and teachers.

                Perks
                - Fully remote, with a yearly team retreat.
                - Four-day weeks in July.
                """,
        },
        new()
        {
            Title = ".NET Developer",
            Company = "Ferngrove Logistics",
            Location = "Columbus, OH (On-site)",
            Url = "https://careers.example.com/ferngrove-logistics/dotnet-developer",
            SalaryRange = "$70,000 - $82,000",
            ResumeVersion = "Backend focus v2",
            Steps =
            [
                new(ApplicationStage.Saved, 20, 17, 45),
                new(ApplicationStage.Applied, 17, 13, 50),
            ],
            Description = """
                The job
                Ferngrove Logistics moves freight for grocery chains across the Midwest. Our dispatch system decides which truck takes each load, and we need another developer to grow it.

                Day to day
                - Write and test services in C# on .NET.
                - Build internal APIs with ASP.NET Core.
                - Model data with Entity Framework and write SQL for reports.
                - Send messages between services with RabbitMQ.
                - Write unit tests with xUnit.

                About you
                - Comfortable with object-oriented design.
                - Used to working in an Agile team with short sprints.
                - Uses Git and reviews code from others.

                A plus
                - Experience with Azure.

                What we offer
                - Stable hours, no on-call rotation.
                - Health insurance from day one.
                """,
        },
        new()
        {
            Title = "Java Developer",
            Company = "Kestrel Ridge Finance",
            Location = "Charlotte, NC (Hybrid)",
            Url = "https://jobs.example.org/kestrel-ridge-finance/java-developer",
            SalaryRange = "$85,000 - $100,000",
            ResumeVersion = "Full stack v3",
            Notes = "A stretch: they want Java, but the job description says they train new hires.",
            Steps = [new(ApplicationStage.Applied, 5, 20, 10)],
            Description = """
                About the position
                Kestrel Ridge Finance builds lending software for credit unions. You will join the loan servicing team.

                Responsibilities
                - Develop backend services in Java with Spring Boot.
                - Publish and consume events with Kafka.
                - Write SQL for PostgreSQL and keep migrations safe.
                - Package services with Docker and run them on Kubernetes.

                Requirements
                - Experience with an object-oriented language. If it is not Java, we will train you.
                - Familiar with Git and pull requests.

                Nice to have
                - Some JavaScript for our internal tools.

                Benefits
                - Paid training during your first three months.
                - Hybrid schedule in Charlotte.
                """,
        },
        new()
        {
            Title = "Junior Full Stack Developer",
            Company = "Driftwood Retail",
            Location = "Remote (US)",
            Url = "https://example.net/careers/driftwood-retail/junior-full-stack-developer",
            ResumeVersion = "Full stack v3",
            Steps = [new(ApplicationStage.Applied, 3, 16, 25)],
        },

        // ---------- Interview ----------
        new()
        {
            Title = "Full Stack Engineer (React + .NET)",
            Company = "Quillstone Analytics",
            Location = "Remote (US)",
            Url = "https://careers.example.com/quillstone-analytics/full-stack-engineer",
            SalaryRange = "$90,000 - $110,000",
            ContactName = "Daniel Okafor",
            ContactEmail = "daniel.okafor@example.com",
            ResumeVersion = "Full stack v3",
            Notes = "Recruiter call went well. Technical interview with two engineers: pair programming on a small React and C# feature. Prepare questions about the on-call rotation.",
            FollowUpInDays = 3,
            Steps =
            [
                new(ApplicationStage.Saved, 30, 15, 0),
                new(ApplicationStage.Applied, 27, 18, 35),
                new(ApplicationStage.Interview, 18, 16, 0),
            ],
            Description = """
                About Quillstone
                Quillstone Analytics turns sales data into dashboards that store managers can read in a minute.

                The role
                You will work across the whole product, from the database to the charts.

                What you will do
                - Build dashboards with React, TypeScript and modern JavaScript.
                - Write the APIs behind them in C# with ASP.NET Core on .NET.
                - Write and tune SQL for large reports.
                - Run everything locally with Docker.

                What we want to see
                - At least one project where you built both the frontend and the backend.
                - Daily use of Git and code reviews.
                - Clear communication in a remote team.

                Benefits
                - Remote first, with a home office budget.
                - Health, dental and vision.
                - Equity for every employee.
                """,
        },
        new()
        {
            Title = "Software Developer",
            Company = "Tidewell Health",
            Location = "Denver, CO (Hybrid)",
            Url = "https://jobs.example.org/tidewell-health/software-developer",
            ContactName = "Priya Raman",
            ContactEmail = "priya.raman@example.com",
            ResumeVersion = "Full stack v3",
            Notes = "First interview with Priya (engineering manager). Next step: a take-home exercise.",
            FollowUpInDays = 0,
            Steps =
            [
                new(ApplicationStage.Applied, 31, 14, 40),
                new(ApplicationStage.Interview, 19, 19, 15),
            ],
            Description = """
                Who we are
                Tidewell Health builds the scheduling system used by 400 clinics. Patients book, move and cancel appointments through our apps.

                What you will do
                - Build features in C# on .NET for our scheduling API.
                - Build screens in Angular and TypeScript.
                - Write SQL and work with our SQL Server databases.
                - Deploy to Azure with the rest of the team.

                About you
                - One or more years of professional experience, or a strong internship.
                - Comfortable with Git.
                - Interested in healthcare and patient privacy.

                Benefits
                - Hybrid schedule in Denver.
                - Full health coverage for you and your family.
                """,
        },
        new()
        {
            Title = "Frontend Engineer (TypeScript)",
            Company = "Cobalt Owl Studio",
            Location = "Remote (Americas)",
            Url = "https://careers.example.com/cobalt-owl-studio/frontend-engineer",
            SalaryRange = "$70,000 - $85,000",
            ResumeVersion = "Frontend focus v1",
            Notes = "Portfolio review went well. They asked for a live coding session next.",
            FollowUpInDays = 6,
            Steps =
            [
                new(ApplicationStage.Saved, 24, 20, 5),
                new(ApplicationStage.Applied, 22, 15, 30),
                new(ApplicationStage.Interview, 15, 17, 20),
            ],
            Description = """
                About the studio
                Cobalt Owl Studio is a small product studio that designs and builds web apps for nonprofits.

                What you will do
                - Build web apps with TypeScript, React and Next.js.
                - Style them with CSS and Tailwind, close to the original designs in Figma.
                - Write end-to-end tests with Playwright.
                - Keep our shared component library up to date.

                What we value
                - Strong JavaScript fundamentals.
                - Clean Git history and helpful code reviews.
                - Care for accessibility.

                Benefits
                - Remote anywhere in the Americas.
                - Flexible hours.
                """,
        },

        // ---------- Offer ----------
        new()
        {
            Title = "Software Engineer I",
            Company = "Larkspur Insurance",
            Location = "Remote (US)",
            Url = "https://jobs.example.org/larkspur-insurance/software-engineer-i",
            SalaryRange = "$85,000 - $95,000",
            ContactName = "Laura Bennett",
            ContactEmail = "laura.bennett@example.com",
            ResumeVersion = "Full stack v2",
            Notes = "Offer received: $90,000, fully remote. Asked for one more week to answer while the Quillstone interviews finish.",
            Steps =
            [
                new(ApplicationStage.Saved, 49, 16, 10),
                new(ApplicationStage.Applied, 47, 14, 45),
                new(ApplicationStage.Interview, 36, 18, 0),
                new(ApplicationStage.Offer, 22, 20, 30),
            ],
            Description = """
                About Larkspur
                Larkspur Insurance sells home and renters insurance online. Our customers get a quote in under five minutes.

                Your team
                The Policy team owns the pages and services where customers buy and change their policies.

                What you will do
                - Build features with React and TypeScript on the frontend.
                - Write backend services in C# with ASP.NET Core on .NET.
                - Write SQL and help keep our data correct.
                - Ship small changes many times a day with our CI/CD pipeline on Azure.

                What we are looking for
                - A computer science degree, a bootcamp or equivalent experience.
                - Projects where you used Git with other people.

                Benefits
                - Fully remote.
                - Yearly bonus.
                - Mentorship program for new engineers.
                """,
        },

        // ---------- Rejected ----------
        new()
        {
            Title = "Python Developer",
            Company = "Ninebark Energy",
            Location = "Remote (US)",
            Url = "https://example.net/careers/ninebark-energy/python-developer",
            SalaryRange = "$80,000 - $95,000",
            Notes = "Automatic rejection email. They wanted more Python experience.",
            Steps =
            [
                new(ApplicationStage.Applied, 48, 17, 0),
                new(ApplicationStage.Rejected, 40, 15, 20),
            ],
            Description = """
                About Ninebark Energy
                We help solar farms predict how much energy they will produce tomorrow.

                What you will do
                - Build data pipelines in Python.
                - Maintain our Django admin and APIs.
                - Store time series data in PostgreSQL and write SQL for reports.
                - Run jobs on AWS with Docker on Linux servers.

                Requirements
                - Two or more years of professional Python.
                - Comfortable with Git.

                Benefits
                - Remote within the US.
                - Paid volunteer days.
                """,
        },
        new()
        {
            Title = "Junior Backend Engineer",
            Company = "Saltmarsh Games",
            Location = "Seattle, WA (Hybrid)",
            Url = "https://careers.example.com/saltmarsh-games/junior-backend-engineer",
            ContactName = "Tom Alvarez",
            ContactEmail = "tom.alvarez@example.com",
            ResumeVersion = "Backend focus v1",
            Notes = "Feedback after the final interview: good C# skills, but they chose someone with more Docker and cloud experience. Keep practicing containers.",
            Steps =
            [
                new(ApplicationStage.Saved, 46, 19, 30),
                new(ApplicationStage.Applied, 44, 13, 25),
                new(ApplicationStage.Interview, 33, 16, 45),
                new(ApplicationStage.Rejected, 21, 18, 10),
            ],
            Description = """
                About Saltmarsh Games
                We make cozy multiplayer games played by millions of people every month.

                The role
                Join the online services team that keeps players connected.

                What you will do
                - Write game backend services in C# on .NET.
                - Cache player data with Redis and store it in PostgreSQL.
                - Write SQL to understand how players use new features.
                - Package services with Docker and run them on Kubernetes.
                - Use Git and review code from your teammates.

                Nice to have
                - Experience with Linux servers.

                Benefits
                - Hybrid schedule in Seattle.
                - Free games and a yearly game jam week.
                """,
        },
        new()
        {
            Title = "Cloud Engineer (Azure)",
            Company = "Ironbark Security",
            Location = "Remote (US)",
            Url = "https://jobs.example.org/ironbark-security/cloud-engineer-azure",
            Notes = "Rejected after the recruiter screen: they need someone with an Azure certification.",
            Steps =
            [
                new(ApplicationStage.Applied, 40, 20, 50),
                new(ApplicationStage.Rejected, 31, 14, 0),
            ],
        },

        // ---------- The rest of the search: shorter cards without a job description ----------
        // A real junior search sends several applications a week: most never get an answer, some get a quick
        // rejection and a few reach an interview. The pace grows from 4 to 7 a week and slows down in the last
        // week. "Full stack v3" gets about twice the answers of "Backend focus v2" and "Frontend focus v1",
        // so the Dashboard can show which resume works best.
        new()
        {
            Title = "Junior .NET Developer",
            Company = "Bluegill Payments",
            Location = "Remote (US)",
            Url = "https://careers.example.com/bluegill-payments/junior-dotnet-developer",
            SalaryRange = "$70,000 - $80,000",
            ResumeVersion = "Backend focus v2",
            Notes = "Generic rejection email, no feedback.",
            Steps = [new(ApplicationStage.Applied, 46, 15, 10), new(ApplicationStage.Rejected, 38, 18, 5)],
        },
        new()
        {
            Title = "Software Developer I",
            Company = "Harrow Hill Bank",
            Location = "Chicago, IL (Hybrid)",
            Url = "https://careers.example.com/harrow-hill-bank/software-developer-i",
            SalaryRange = "$78,000 - $88,000",
            ResumeVersion = "Full stack v3",
            Notes = "Two interview rounds. They chose an internal candidate.",
            Steps =
            [
                new(ApplicationStage.Applied, 42, 14, 30),
                new(ApplicationStage.Interview, 33, 17, 0),
                new(ApplicationStage.Rejected, 24, 19, 40),
            ],
        },
        new()
        {
            Title = "Junior Web Developer",
            Company = "Mossgate Labs",
            Location = "Remote (US)",
            Url = "https://jobs.example.org/mossgate-labs/junior-web-developer",
            ResumeVersion = "Frontend focus v1",
            Steps = [new(ApplicationStage.Applied, 41, 20, 15)],
        },
        new()
        {
            Title = "Associate Software Engineer",
            Company = "Redfern Logistics",
            Location = "Memphis, TN (On-site)",
            Url = "https://careers.example.com/redfern-logistics/associate-software-engineer",
            SalaryRange = "$65,000 - $75,000",
            ResumeVersion = "Backend focus v2",
            Steps = [new(ApplicationStage.Applied, 39, 16, 45)],
        },
        new()
        {
            Title = "Junior Full Stack Developer",
            Company = "Copperleaf Health",
            Location = "Remote (US)",
            Url = "https://careers.example.com/copperleaf-health/junior-full-stack-developer",
            ResumeVersion = "Full stack v3",
            Notes = "Rejected a week later: the position was filled.",
            Steps = [new(ApplicationStage.Applied, 37, 13, 20), new(ApplicationStage.Rejected, 30, 15, 55)],
        },
        new()
        {
            Title = ".NET Developer (Entry Level)",
            Company = "Willowmere Insurance",
            Location = "Hartford, CT (Hybrid)",
            Url = "https://careers.example.com/willowmere-insurance/dotnet-developer-entry-level",
            SalaryRange = "$72,000 - $82,000",
            ResumeVersion = "Backend focus v2",
            Steps = [new(ApplicationStage.Applied, 35, 18, 0)],
        },
        new()
        {
            Title = "Junior Software Engineer",
            Company = "Starling Data",
            Location = "Remote (Americas)",
            Url = "https://jobs.example.net/starling-data/junior-software-engineer",
            SalaryRange = "$80,000 - $90,000",
            ResumeVersion = "Full stack v3",
            Notes = "Did not pass the timed algorithms test. Practice more coding problems with a timer.",
            Steps =
            [
                new(ApplicationStage.Applied, 34, 15, 35),
                new(ApplicationStage.Interview, 26, 18, 20),
                new(ApplicationStage.Rejected, 17, 14, 10),
            ],
        },
        new()
        {
            Title = "React Developer",
            Company = "Thistle & Co",
            Location = "Remote (US)",
            Url = "https://careers.example.com/thistle-and-co/react-developer",
            ResumeVersion = "Frontend focus v1",
            Steps = [new(ApplicationStage.Applied, 33, 19, 25)],
        },
        new()
        {
            Title = "Software Engineer (New Grad)",
            Company = "Granite Peak Software",
            Location = "Salt Lake City, UT (Hybrid)",
            Url = "https://careers.example.com/granite-peak-software/software-engineer-new-grad",
            SalaryRange = "$85,000 - $95,000",
            ResumeVersion = "Full stack v3",
            Notes = "Final round with the CTO. Feedback: strong frontend, wants more experience writing tests.",
            Steps =
            [
                new(ApplicationStage.Applied, 31, 14, 5),
                new(ApplicationStage.Interview, 22, 16, 30),
                new(ApplicationStage.Rejected, 13, 20, 0),
            ],
        },
        new()
        {
            Title = "Junior Backend Developer",
            Company = "Lanternfish Media",
            Location = "Remote (US)",
            Url = "https://jobs.example.org/lanternfish-media/junior-backend-developer",
            ResumeVersion = "Backend focus v2",
            Steps = [new(ApplicationStage.Applied, 30, 17, 50), new(ApplicationStage.Rejected, 22, 13, 30)],
        },
        new()
        {
            Title = "Full Stack Developer (Junior)",
            Company = "Amberline Travel",
            Location = "Orlando, FL (Hybrid)",
            Url = "https://careers.example.com/amberline-travel/full-stack-developer-junior",
            SalaryRange = "$68,000 - $78,000",
            ResumeVersion = "Full stack v3",
            Steps = [new(ApplicationStage.Applied, 28, 16, 0), new(ApplicationStage.Rejected, 21, 19, 15)],
        },
        new()
        {
            Title = "C# Developer",
            Company = "Cedar Hollow Systems",
            Location = "Raleigh, NC (On-site)",
            Url = "https://careers.example.com/cedar-hollow-systems/csharp-developer",
            ResumeVersion = "Backend focus v2",
            Steps = [new(ApplicationStage.Applied, 27, 13, 40)],
        },
        new()
        {
            Title = "Frontend Developer",
            Company = "Fjordline Shipping",
            Location = "Remote (US)",
            Url = "https://jobs.example.net/fjordline-shipping/frontend-developer",
            ResumeVersion = "Frontend focus v1",
            Notes = "Rejected: they need three years of Angular.",
            Steps = [new(ApplicationStage.Applied, 26, 20, 30), new(ApplicationStage.Rejected, 16, 15, 0)],
        },
        new()
        {
            Title = "Junior Software Developer",
            Company = "Wrenfield Education",
            Location = "Remote (US)",
            Url = "https://careers.example.com/wrenfield-education/junior-software-developer",
            SalaryRange = "$65,000 - $72,000",
            ResumeVersion = "Full stack v3",
            Steps = [new(ApplicationStage.Applied, 24, 15, 15)],
        },
        new()
        {
            Title = "Associate Developer (.NET)",
            Company = "Basalt Cloud",
            Location = "Portland, OR (Hybrid)",
            Url = "https://careers.example.com/basalt-cloud/associate-developer-dotnet",
            ResumeVersion = "Backend focus v2",
            Steps = [new(ApplicationStage.Applied, 23, 18, 45)],
        },
        new()
        {
            Title = "Junior Full Stack Engineer",
            Company = "Hollowbrook Bank",
            Location = "Remote (US)",
            Url = "https://careers.example.com/hollowbrook-bank/junior-full-stack-engineer",
            SalaryRange = "$82,000 - $92,000",
            ResumeVersion = "Full stack v3",
            Notes = "Phone screen done. Waiting for a date for the technical round.",
            FollowUpInDays = 5,
            Steps = [new(ApplicationStage.Applied, 21, 14, 20), new(ApplicationStage.Interview, 12, 17, 30)],
        },
        new()
        {
            Title = "Web Developer",
            Company = "Pebblecreek Retail",
            Location = "Remote (US)",
            Url = "https://jobs.example.org/pebblecreek-retail/web-developer",
            ResumeVersion = "Frontend focus v1",
            Steps = [new(ApplicationStage.Applied, 20, 19, 0)],
        },
        new()
        {
            Title = "Software Engineer I",
            Company = "Juniper Row Analytics",
            Location = "Minneapolis, MN (Hybrid)",
            Url = "https://careers.example.com/juniper-row-analytics/software-engineer-i",
            SalaryRange = "$75,000 - $85,000",
            ResumeVersion = "Backend focus v2",
            Steps = [new(ApplicationStage.Applied, 19, 16, 25)],
        },
        new()
        {
            Title = "Junior Tools Developer (C#)",
            Company = "Sparrowhawk Games",
            Location = "Remote (Americas)",
            Url = "https://jobs.example.net/sparrowhawk-games/junior-tools-developer",
            ResumeVersion = "Backend focus v2",
            Steps = [new(ApplicationStage.Applied, 18, 13, 55), new(ApplicationStage.Rejected, 10, 18, 40)],
        },
        new()
        {
            Title = "Full Stack Developer",
            Company = "Clearwater Civic Tech",
            Location = "Remote (US)",
            Url = "https://careers.example.com/clearwater-civic-tech/full-stack-developer",
            ResumeVersion = "Full stack v3",
            FollowUpInDays = 2,
            Steps = [new(ApplicationStage.Applied, 16, 20, 10)],
        },
        new()
        {
            Title = "Junior React Developer",
            Company = "Opaline Studio",
            Location = "Miami, FL (Hybrid)",
            Url = "https://careers.example.com/opaline-studio/junior-react-developer",
            ResumeVersion = "Frontend focus v1",
            Steps = [new(ApplicationStage.Applied, 15, 15, 40)],
        },
        new()
        {
            Title = "Software Developer",
            Company = "Tamarack Energy",
            Location = "Houston, TX (On-site)",
            Url = "https://careers.example.com/tamarack-energy/software-developer",
            SalaryRange = "$76,000 - $86,000",
            ResumeVersion = "Full stack v3",
            FollowUpInDays = -2,
            Steps = [new(ApplicationStage.Applied, 14, 17, 15)],
        },
        new()
        {
            Title = "Junior .NET Engineer",
            Company = "Bramblewood Foods",
            Location = "Remote (US)",
            Url = "https://jobs.example.org/bramblewood-foods/junior-dotnet-engineer",
            ResumeVersion = "Backend focus v2",
            FollowUpInDays = 1,
            Steps = [new(ApplicationStage.Applied, 12, 14, 0)],
        },
        new()
        {
            Title = "Junior Full Stack Developer",
            Company = "Kiteline Mobility",
            Location = "Remote (US)",
            Url = "https://careers.example.com/kiteline-mobility/junior-full-stack-developer",
            ResumeVersion = "Full stack v3",
            Notes = "Quick rejection: they moved forward with candidates in their time zone.",
            Steps = [new(ApplicationStage.Applied, 11, 19, 35), new(ApplicationStage.Rejected, 4, 16, 20)],
        },
        new()
        {
            Title = "Frontend Engineer (Junior)",
            Company = "Lumen Grove",
            Location = "Remote (Americas)",
            Url = "https://jobs.example.net/lumen-grove/frontend-engineer-junior",
            ResumeVersion = "Frontend focus v1",
            FollowUpInDays = 8,
            Steps = [new(ApplicationStage.Applied, 9, 13, 15)],
        },
        new()
        {
            Title = "Associate Software Engineer",
            Company = "Seabright Telecom",
            Location = "Atlanta, GA (Hybrid)",
            Url = "https://careers.example.com/seabright-telecom/associate-software-engineer",
            SalaryRange = "$74,000 - $84,000",
            ResumeVersion = "Full stack v3",
            Steps = [new(ApplicationStage.Applied, 6, 18, 50)],
        },
        new()
        {
            Title = "Backend Developer (Junior)",
            Company = "Ashgrove Legal Tech",
            Location = "Remote (US)",
            Url = "https://careers.example.com/ashgrove-legal-tech/backend-developer-junior",
            ResumeVersion = "Backend focus v2",
            Steps = [new(ApplicationStage.Applied, 4, 15, 5)],
        },
        new()
        {
            Title = "Junior Developer (C# and React)",
            Company = "Riverstone Payroll",
            Location = "Remote (US)",
            Url = "https://jobs.example.org/riverstone-payroll/junior-developer",
            SalaryRange = "$70,000 - $80,000",
            ResumeVersion = "Full stack v3",
            Steps = [new(ApplicationStage.Applied, 2, 20, 0)],
        },
        new()
        {
            Title = "Junior Software Engineer",
            Company = "Glasswing Health",
            Location = "Boston, MA (Hybrid)",
            Url = "https://careers.example.com/glasswing-health/junior-software-engineer",
            Notes = "Referral possible through a classmate. Ask before applying.",
            Steps = [new(ApplicationStage.Saved, 3, 17, 10)],
        },
        new()
        {
            Title = "Full Stack Developer",
            Company = "Oakhaven Robotics",
            Location = "Remote (US)",
            Url = "https://careers.example.com/oakhaven-robotics/full-stack-developer",
            SalaryRange = "$80,000 - $95,000",
            Steps = [new(ApplicationStage.Saved, 1, 14, 45)],
        },
    ];

    #endregion
}
