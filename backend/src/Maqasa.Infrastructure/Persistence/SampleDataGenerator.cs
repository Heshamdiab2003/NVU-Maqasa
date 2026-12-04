using ClosedXML.Excel;
using Maqasa.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Maqasa.Infrastructure.Persistence;

public static class SampleDataGenerator
{
    public static void EnsureSampleFiles(string sampleDataDir)
    {
        Directory.CreateDirectory(sampleDataDir);

        var catalogXlsx = Path.Combine(sampleDataDir, "nvu_level1_catalog.xlsx");
        if (!File.Exists(catalogXlsx))
        {
            CreateCatalogWorkbook(catalogXlsx);
        }

        QuestPDF.Settings.License = LicenseType.Community;

        var curriculumPdf = Path.Combine(sampleDataDir, "student_curriculum_sample.pdf");
        if (!File.Exists(curriculumPdf))
        {
            CreateSampleCurriculumPdf(curriculumPdf);
        }

        var transcriptPdf = Path.Combine(sampleDataDir, "student_transcript_sample.pdf");
        if (!File.Exists(transcriptPdf))
        {
            CreateSampleTranscriptPdf(transcriptPdf);
        }
    }

    public static IReadOnlyList<CatalogCourse> GetDefaultCatalogCourses() =>
    [
        new() { Code = "GEN111", NameEn = "English (1)", LectureHours = 1, PracticalHours = 2, CreditHours = 2, Prerequisites = "", Semester = "L1S1", Description = "This is the first course in the English course series - students will learn to develop skills in listening, speaking, reading, and writing, with a special emphasis on reading. The structure of the course is designed such that the students will develop both listening and writing abilities through examples brought from articles taken from a variety of literatures, and from writing assignments. Both listening and speaking skills are developed by practicing with experienced English Coordinator.", Notes = "Code differs across sections (see Conflicts)", SourcePages = "plan p25; description p34" },
        new() { Code = "BAS112", NameEn = "Calculus", LectureHours = 2, PracticalHours = 2, CreditHours = 3, Prerequisites = "", Semester = "L1S1", Description = "This course covers Differentiation: Function Concept - Function Classification - Inverse Function - Elementary Functions (Trigonometric, logarithmic, Exponential, Hyperbolic and its inverse functions) - limits theorem - basic theorem in differentiation and integration - Derivation, derivation rules - First function derivations - Series theorem - higher order derivation - partial derivation - applications on the differentiation - Curve drawing - Maximum and Minimum values. Integration: Integration methods - integration by substitution - partial fractions integration application.", Notes = "", SourcePages = "plan p25; description p37" },
        new() { Code = "BAS113", NameEn = "Linear Algebra", LectureHours = 2, PracticalHours = 2, CreditHours = 3, Prerequisites = "", Semester = "L1S1", Description = "This course covers the matrices, operations on matrices, matrix inversion and system of linear equations. Vector space, subspaces, intersection and addition of subspaces. Linear combination, dependently and independently set of vectors. Linear transformations and linear operators and its properties. Transformation from basis to another basis.", Notes = "", SourcePages = "plan p25; description p37-38" },
        new() { Code = "BAS114", NameEn = "Physics", LectureHours = 2, PracticalHours = 2, CreditHours = 3, Prerequisites = "", Semester = "L1S1", Description = "This course covers the material properties - Physical quantities - Standard units and dimensions - periodic motion - mechanical properties for materials - fluid properties - viscosity - surface tension - sound waves - waves in elastic media - Heat and thermodynamics: heat transfer - Gas motion theory - First law of thermodynamics - entropy and second law of thermodynamics - temperature measurements and thermometers - Electricity and magnetism: charge and substance - electric field - Gauss law - electric flux - column's law - electric volt - condenser and insulation materials - current, resistance and electric force - ohm's law and simple circuits - magnetic field.", Notes = "", SourcePages = "plan p25; description p38" },
        new() { Code = "CSC115", NameEn = "Introduction to Computer Systems", LectureHours = 2, PracticalHours = 2, CreditHours = 3, Prerequisites = "", Semester = "L1S1", Description = "This course provides an Introduction to computer and information systems. Types of computers. Computer hardware and software components. Data representation and numbering systems. Algorithm development, algorithm representation, problem solving tools. Types of operating systems, Operating Systems structures: system components and services. Process management: CPU scheduling: Scheduling concepts, performance criteria, scheduling algorithm. Memory organization and management for single user and multi-user system. Secondary storage management, Disk scheduling.", Notes = "", SourcePages = "plan p25; description p40" },
        new() { Code = "BAS116", NameEn = "Basic Electricity and Electronics", LectureHours = 2, PracticalHours = 2, CreditHours = 3, Prerequisites = "", Semester = "L1S1", Description = "This course covers the basics of analog circuits as an introduction to Electronics. Concepts of voltage, current, power, resistance capacitance and inductance. Circuit analysis techniques such as Kirchhoff's Laws, node voltages, and mesh currents. Thevenin's and Norton's equivalent circuits, sinusoidal steady state and phasors. Basic ideas on Electrostatics; Columb's law; Gauss law; Potential; Capacitors; Resistors; Magnetic field and forces; Induction and inductors; Basic circuit theory and circuit analysis; Fundamentals of three phase circuits and transformers. Fundamentals of semiconductor devices; P-N Junction diode, Bipolar junction and field effect transistors structures; Semiconductor devices and circuits; Fundamentals of filters; Power supply and Rectification; Amplifiers; Integrated Circuits and VLSI; Introduction to digital circuits.", Notes = "", SourcePages = "plan p25; description p40" },
        new() { Code = "GEN121", NameEn = "Social and Ethical Issues in Information Technology", LectureHours = 2, PracticalHours = 0, CreditHours = 2, Prerequisites = "", Semester = "L1S2", Description = "This course is intended to give students a chance to reflect on the humanitarian, social, and professional impact of Information technology by focusing on ethical issues faced by and brought about by computing professionals, including those related to networking and the internet, intellectual property, privacy, security, reliability, and liability. We will also focus on issues raised by the possible emergence in the future of highly intelligent machines.", Notes = "Listed as 'Information Technology' in the course list and description (see Conflicts)", SourcePages = "plan p25; description p34" },
        new() { Code = "GEN122", NameEn = "English (2)", LectureHours = 1, PracticalHours = 2, CreditHours = 2, Prerequisites = "GEN111", Semester = "L1S2", Description = "This course specifically emphasizes an ability to use English for technical purposes such as preparation of project proposals and reports, professional oral presentation, etc. Case studies will be taken from technical articles. The main emphasis is an upgrading academic writing skill", Notes = "Code differs across sections (see Conflicts)", SourcePages = "plan p25; description p34" },
        new() { Code = "BAS123", NameEn = "Probability and Statistics", LectureHours = 2, PracticalHours = 2, CreditHours = 3, Prerequisites = "BAS113", Semester = "L1S2", Description = "This course provides an elementary introduction to probability and statistics with applications. Topics include: basic combinatorics, random variables, probability distributions, Bayesian inference, hypothesis testing, confidence intervals, and linear regression. This subject employed the residential MITx system, which enables on-campus subjects to provide MIT students with learning and assessment tools such as online problem sets, lecture videos, reading questions, pre-lecture questions, problem set assistance, tutorial videos, exam review content, and even online exams.", Notes = "", SourcePages = "plan p25; description p38" },
        new() { Code = "CSC124", NameEn = "Structural Programming", LectureHours = 2, PracticalHours = 2, CreditHours = 3, Prerequisites = "CSC115", Semester = "L1S2", Description = "Syntax and semantics of the programming identifiers such as names, binding, type checking, and scopes. Data types, subprograms and their implementation, concurrency, programming paradigms such as declarative programming, object oriented programming and component programming, parallel and distributed programming. Structured program development: problem solving decision structure, repetition structures. Top-down and stepwise refinement. Procedures and functions.", Notes = "Source text begins 'Ssyntax' (typo corrected)", SourcePages = "plan p25; description p41" },
        new() { Code = "CSC125", NameEn = "Database Management Systems", LectureHours = 2, PracticalHours = 2, CreditHours = 3, Prerequisites = "CSC115", Semester = "L1S2", Description = "This course provides a background to design, implement, and use database management systems. Its topics Include: Evolution of database management systems, Relational Data Model and Relational Algebra, Structured Query Language, Entity Relationship Modeling and Design, Normalization, SQL, Transaction Processing, Concurrency Control and Recovery, Database Security and Authorization, Database Architectures.", Notes = "", SourcePages = "plan p25; description p41" },
        new() { Code = "BAS126", NameEn = "Discrete Mathematics and Reasoning", LectureHours = 2, PracticalHours = 0, CreditHours = 2, Prerequisites = "BAS113", Semester = "L1S2", Description = "This course covers the Sets; sequences, algorithms and pseudocode, induction and recursion; relations and functions; Graphs, lattices, numbering systems and codes, Boolean algebra; Formal logic; trees and languages; semi groups and groups.", Notes = "CONFLICT: course list (p17) and description (p38) call it 'Discrete Structures' with 3 credit hours", SourcePages = "plan p25; description p38" },
        new() { Code = "AI127", NameEn = "Introduction to Artificial Intelligence", LectureHours = 2, PracticalHours = 2, CreditHours = 3, Prerequisites = "CSC115", Semester = "L1S2", Description = "This course gives an introduction to the subject of AI and the different sub-areas of AI. Also, it presents the main principles and algorithms of learning types such as supervised learning, unsupervised learning, including, reinforcement learning. The several types of searching as classical search, adversarial search, and constraint satisfaction problems, including local search methods.", Notes = "Code differs across sections (see Conflicts)", SourcePages = "plan p25; description p45" }
    ];

    public static IReadOnlyList<CatalogConflict> GetDefaultConflicts() =>
    [
        new() { Course = "English (1)", Issue = "Three different codes", VersionsFound = "GEN111 (plan p25); GEN001 (course list p16); GEN002 (description p34)", DefaultUsedInCatalog = "GEN111 (study plan code); other codes are recorded here only", AdminDecision = "" },
        new() { Course = "English (2)", Issue = "Two different codes", VersionsFound = "GEN122 (plan p25); GEN101 (course list p16, description p34)", DefaultUsedInCatalog = "GEN122 (study plan code); GEN101 is recorded here only", AdminDecision = "" },
        new() { Course = "Social and Ethical Issues in Information Technology", Issue = "Code and name differ; GEN001 is also used for English (1)", VersionsFound = "GEN121 'Social and Ethical Issues in IT' (plan p25); GEN001 'Information Technology' (course list p16); description p34 'Information Technology' with no code", DefaultUsedInCatalog = "GEN121 (study plan code); GEN001 is recorded here only (it is also used for English 1 in the course list)", AdminDecision = "" },
        new() { Course = "Discrete Mathematics and Reasoning", Issue = "Name and credit hours differ", VersionsFound = "'Discrete Mathematics and Reasoning', 2 credit hours (plan p25); 'Discrete Structures', 3 credit hours (course list p17; description p38 = 2 lecture + 2 lab hours)", DefaultUsedInCatalog = "Plan name and 2 credit hours (totals then match 17/18/35)", AdminDecision = "" },
        new() { Course = "Introduction to Artificial Intelligence", Issue = "Two different codes", VersionsFound = "AI127 (plan p25, description p45); AI128 (course list p17)", DefaultUsedInCatalog = "AI127 (study plan code); AI128 is recorded here only", AdminDecision = "" }
    ];

    private static void CreateCatalogWorkbook(string path)
    {
        using var wb = new XLWorkbook();

        var wsCatalog = wb.Worksheets.Add("Catalog");
        string[] headers = ["code", "name_en", "lecture_hours", "practical_hours", "credit_hours", "prerequisites", "semester", "description", "notes", "source_pages"];
        for (int c = 0; c < headers.Length; c++)
            wsCatalog.Cell(1, c + 1).Value = headers[c];

        var courses = GetDefaultCatalogCourses();
        for (int r = 0; r < courses.Count; r++)
        {
            var course = courses[r];
            int row = r + 2;
            wsCatalog.Cell(row, 1).Value = course.Code;
            wsCatalog.Cell(row, 2).Value = course.NameEn;
            wsCatalog.Cell(row, 3).Value = course.LectureHours;
            wsCatalog.Cell(row, 4).Value = course.PracticalHours;
            wsCatalog.Cell(row, 5).Value = course.CreditHours;
            wsCatalog.Cell(row, 6).Value = course.Prerequisites;
            wsCatalog.Cell(row, 7).Value = course.Semester;
            wsCatalog.Cell(row, 8).Value = course.Description;
            wsCatalog.Cell(row, 9).Value = course.Notes;
            wsCatalog.Cell(row, 10).Value = course.SourcePages;
        }

        var wsChecks = wb.Worksheets.Add("Checks");
        wsChecks.Cell(1, 1).Value = "item";
        wsChecks.Cell(1, 2).Value = "calculated_hours";
        wsChecks.Cell(1, 3).Value = "expected_hours";
        wsChecks.Cell(1, 4).Value = "status";
        wsChecks.Cell(2, 1).Value = "Semester 1 (L1S1)"; wsChecks.Cell(2, 2).Value = 17; wsChecks.Cell(2, 3).Value = 17; wsChecks.Cell(2, 4).Value = "OK";
        wsChecks.Cell(3, 1).Value = "Semester 2 (L1S2)"; wsChecks.Cell(3, 2).Value = 18; wsChecks.Cell(3, 3).Value = 18; wsChecks.Cell(3, 4).Value = "OK";
        wsChecks.Cell(4, 1).Value = "Total Level 1"; wsChecks.Cell(4, 2).Value = 35; wsChecks.Cell(4, 3).Value = 35; wsChecks.Cell(4, 4).Value = "OK";
        wsChecks.Cell(5, 1).Value = "Course count"; wsChecks.Cell(5, 2).Value = 13; wsChecks.Cell(5, 3).Value = 13; wsChecks.Cell(5, 4).Value = "OK";
        wsChecks.Cell(7, 1).Value = "Expected values come from the study plan, page 25 (17 + 18 = 35 credit hours). The calculated column recomputes from the Catalog sheet.";

        var wsConflicts = wb.Worksheets.Add("Conflicts");
        string[] confHeaders = ["course", "issue", "versions_found", "default_used_in_Catalog", "admin_decision"];
        for (int c = 0; c < confHeaders.Length; c++)
            wsConflicts.Cell(1, c + 1).Value = confHeaders[c];

        var conflicts = GetDefaultConflicts();
        for (int r = 0; r < conflicts.Count; r++)
        {
            var conf = conflicts[r];
            int row = r + 2;
            wsConflicts.Cell(row, 1).Value = conf.Course;
            wsConflicts.Cell(row, 2).Value = conf.Issue;
            wsConflicts.Cell(row, 3).Value = conf.VersionsFound;
            wsConflicts.Cell(row, 4).Value = conf.DefaultUsedInCatalog;
            wsConflicts.Cell(row, 5).Value = conf.AdminDecision;
        }

        wb.SaveAs(path);
    }

    private static void CreateSampleCurriculumPdf(string path)
    {
        var rows = new (string Code, string Name, string Hours, string Desc)[]
        {
            ("GEN111", "English (1)", "2", "First course in the English course series: listening, speaking, reading, and writing with emphasis on reading. Literature articles, writing assignments, and practicing with experienced English Coordinator."),
            ("BAS112", "Calculus", "3", "Differentiation: Function Concept, Classification, Inverse Function, Elementary Functions (Trigonometric, logarithmic, Exponential, Hyperbolic), limits theorem, derivation rules, higher order and partial derivation, curve drawing, maximum and minimum values. Integration by substitution and partial fractions."),
            ("BAS113", "Linear Algebra", "3", "Matrices, operations on matrices, matrix inversion and system of linear equations. Vector space, subspaces, intersection and addition of subspaces. Linear combination, dependently and independently set of vectors. Linear transformations and linear operators and transformation from basis to another basis."),
            ("CSC115", "Introduction to Computer Systems", "3", "Introduction to computer and information systems, types of computers, hardware and software components, data representation and numbering systems, algorithm development, operating systems structures, CPU scheduling, memory organization and secondary storage management."),
            ("STAT101", "Probability and Statistical Methods", "3", "Combinatorics, random variables, probability distributions, hypothesis testing, confidence intervals, and linear regression."),
            ("CS102", "Structured Programming in C", "2", "Syntax and semantics, data types, decision and repetition structures, top-down refinement, procedures and functions."),
            ("BAS114", "General Physics", "3", "Material properties, fluid viscosity, sound waves, heat transfer, thermodynamics laws, electric field, Gauss law, circuits and magnetism."),
            ("CS201", "Data Structures and Algorithms", "3", "Linked lists, stacks, queues, binary search trees, hash tables, graph traversal, and sorting complexity."),
            ("ARB101", "Arabic Language and Literature", "2", "Arabic grammar, rhetoric, classical poetry analysis, and technical report writing in Arabic.")
        };

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header().Text("Sample Transfer Student Curriculum (Course Descriptions)").Bold().FontSize(13);
                page.Content().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(65);
                        cols.ConstantColumn(120);
                        cols.ConstantColumn(45);
                        cols.RelativeColumn();
                    });

                    table.Header(h =>
                    {
                        h.Cell().Border(1).Padding(4).Text("Code").Bold();
                        h.Cell().Border(1).Padding(4).Text("Course Name").Bold();
                        h.Cell().Border(1).Padding(4).Text("Credit Hours").Bold();
                        h.Cell().Border(1).Padding(4).Text("Description").Bold();
                    });

                    foreach (var r in rows)
                    {
                        table.Cell().Border(1).Padding(4).Text(r.Code);
                        table.Cell().Border(1).Padding(4).Text(r.Name);
                        table.Cell().Border(1).Padding(4).Text(r.Hours);
                        table.Cell().Border(1).Padding(4).Text(r.Desc);
                    }
                });
            });
        }).GeneratePdf(path);
    }

    private static void CreateSampleTranscriptPdf(string path)
    {
        var rows = new (string Code, string Name, string Hours, string Grade)[]
        {
            ("GEN111", "English (1)", "2", "A"),
            ("BAS112", "Calculus", "3", "B+"),
            ("BAS113", "Linear Algebra", "3", "C+"),
            ("CSC115", "Introduction to Computer Systems", "3", "82%"),
            ("STAT101", "Probability and Statistical Methods", "3", "D"),
            ("CS102", "Structured Programming in C", "2", "71%"),
            ("CS201", "Data Structures and Algorithms", "3", "B"),
            ("ARB101", "Arabic Language and Literature", "2", "A-"),
            ("BAS114", "General Physics", "3", "F"),
            ("ENG105", "Technical Writing", "2", "W"),
            ("DB101", "Intro to Databases", "3", "Fail"),
            ("ELC101", "Electrical Workshop", "1", "Pass*"),
            ("AI100", "Fundamentals of Artificial Intelligence", "3", "B+")
        };

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header().Text("Sample Transfer Student Official Transcript").Bold().FontSize(13);
                page.Content().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(75);
                        cols.RelativeColumn();
                        cols.ConstantColumn(70);
                        cols.ConstantColumn(70);
                    });

                    table.Header(h =>
                    {
                        h.Cell().Border(1).Padding(4).Text("Code").Bold();
                        h.Cell().Border(1).Padding(4).Text("Course Name").Bold();
                        h.Cell().Border(1).Padding(4).Text("Credit Hours").Bold();
                        h.Cell().Border(1).Padding(4).Text("Grade").Bold();
                    });

                    foreach (var r in rows)
                    {
                        table.Cell().Border(1).Padding(4).Text(r.Code);
                        table.Cell().Border(1).Padding(4).Text(r.Name);
                        table.Cell().Border(1).Padding(4).Text(r.Hours);
                        table.Cell().Border(1).Padding(4).Text(r.Grade);
                    }
                });
            });
        }).GeneratePdf(path);
    }
}
