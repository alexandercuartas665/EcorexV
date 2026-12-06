using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;

namespace Ecorex.SuperAdmin.Components.Pages.Mantenimientos;

/// <summary>
/// Iconos de trazo (tipo lucide) e ILUSTRACIONES ANIMADAS de equipos del modulo de Mantenimientos (ADR-0222).
/// Generado desde la maqueta aprobada (deploy/maquetas/mantenimientos/js/icons.js): SVG + CSS sin librerias; las
/// animaciones viven en wwwroot/mantenimientos.css (.eqsvg). Solo ASCII.
/// </summary>
public static partial class MttoSvg
{
    private static readonly Dictionary<string, string> Paths = new(StringComparer.Ordinal)
    {
        ["wrench"] = @"<path d=""M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z""/>",
        ["plus"] = @"<path d=""M12 5v14M5 12h14""/>",
        ["filter"] = @"<path d=""M22 3H2l8 9.46V19l4 2v-8.54L22 3z""/>",
        ["bookmark"] = @"<path d=""M19 21l-7-5-7 5V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2z""/>",
        ["sort"] = @"<path d=""M3 6h11M3 12h7M3 18h4M18 5v14M18 19l3-3M18 19l-3-3""/>",
        ["group"] = @"<rect x=""3"" y=""3"" width=""7"" height=""7"" rx=""1.5""/><rect x=""14"" y=""3"" width=""7"" height=""7"" rx=""1.5""/><rect x=""3"" y=""14"" width=""7"" height=""7"" rx=""1.5""/><rect x=""14"" y=""14"" width=""7"" height=""7"" rx=""1.5""/>",
        ["columns"] = @"<path d=""M4 5h16M4 12h16M4 19h16""/>",
        ["pin"] = @"<path d=""M12 17v5""/><path d=""M9 10.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1v-.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V7a1 1 0 0 1 1-1 2 2 0 0 0 0-4H8a2 2 0 0 0 0 4 1 1 0 0 1 1 1z""/>",
        ["download"] = @"<path d=""M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4""/><path d=""M7 10l5 5 5-5""/><path d=""M12 15V3""/>",
        ["file"] = @"<path d=""M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z""/><path d=""M14 2v6h6""/>",
        ["search"] = @"<circle cx=""11"" cy=""11"" r=""7""/><path d=""M21 21l-4.3-4.3""/>",
        ["x"] = @"<path d=""M18 6 6 18M6 6l12 12""/>",
        ["chevd"] = @"<path d=""m6 9 6 6 6-6""/>",
        ["chevr"] = @"<path d=""m9 18 6-6-6-6""/>",
        ["chevl"] = @"<path d=""m15 18-6-6 6-6""/>",
        ["calendar"] = @"<rect x=""3"" y=""4"" width=""18"" height=""18"" rx=""2""/><path d=""M16 2v4M8 2v4M3 10h18""/>",
        ["clock"] = @"<circle cx=""12"" cy=""12"" r=""9""/><path d=""M12 7v5l3 2""/>",
        ["user"] = @"<circle cx=""12"" cy=""8"" r=""4""/><path d=""M4 21a8 8 0 0 1 16 0""/>",
        ["users"] = @"<path d=""M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2""/><circle cx=""9"" cy=""7"" r=""4""/><path d=""M22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75""/>",
        ["building"] = @"<rect x=""4"" y=""2"" width=""16"" height=""20"" rx=""2""/><path d=""M9 22v-4h6v4M8 6h.01M16 6h.01M12 6h.01M12 10h.01M12 14h.01M16 10h.01M16 14h.01M8 10h.01M8 14h.01""/>",
        ["tag"] = @"<path d=""M12.59 2.59A2 2 0 0 0 11.17 2H4a2 2 0 0 0-2 2v7.17a2 2 0 0 0 .59 1.42l8.7 8.7a2.43 2.43 0 0 0 3.42 0l6.58-6.58a2.43 2.43 0 0 0 0-3.42z""/><circle cx=""7.5"" cy=""7.5"" r=""1""/>",
        ["history"] = @"<path d=""M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8""/><path d=""M3 3v5h5M12 7v5l4 2""/>",
        ["table"] = @"<rect x=""3"" y=""3"" width=""18"" height=""18"" rx=""2""/><path d=""M3 9h18M3 15h18M9 3v18""/>",
        ["list"] = @"<path d=""M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01""/>",
        ["grid"] = @"<rect x=""3"" y=""3"" width=""7"" height=""7"" rx=""1""/><rect x=""14"" y=""3"" width=""7"" height=""7"" rx=""1""/><rect x=""14"" y=""14"" width=""7"" height=""7"" rx=""1""/><rect x=""3"" y=""14"" width=""7"" height=""7"" rx=""1""/>",
        ["settings"] = @"<circle cx=""12"" cy=""12"" r=""3""/><path d=""M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z""/>",
        ["play"] = @"<path d=""M6 4l14 8-14 8z""/>",
        ["pause"] = @"<path d=""M7 4h3v16H7zM14 4h3v16h-3z""/>",
        ["edit"] = @"<path d=""M12 20h9""/><path d=""M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4 12.5-12.5z""/>",
        ["trash"] = @"<path d=""M3 6h18""/><path d=""M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2""/><path d=""M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6""/><path d=""M10 11v6M14 11v6""/>",
        ["link"] = @"<path d=""M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71""/><path d=""M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71""/>",
        ["copy"] = @"<rect x=""9"" y=""9"" width=""13"" height=""13"" rx=""2""/><path d=""M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1""/>",
        ["flow"] = @"<circle cx=""6"" cy=""19"" r=""3""/><path d=""M9 19h8.5a3.5 3.5 0 0 0 0-7h-11a3.5 3.5 0 0 1 0-7H15""/><circle cx=""18"" cy=""5"" r=""3""/>",
        ["board"] = @"<rect x=""3"" y=""3"" width=""18"" height=""18"" rx=""2""/><path d=""M8 7v7M12 7v4M16 7v9""/>",
        ["check"] = @"<path d=""M20 6 9 17l-5-5""/>",
        ["checkc"] = @"<circle cx=""12"" cy=""12"" r=""9""/><path d=""m8 12 3 3 5-6""/>",
        ["alert"] = @"<path d=""m21.73 18-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3""/><path d=""M12 9v4M12 17h.01""/>",
        ["bolt"] = @"<path d=""M13 2 3 14h9l-1 8 10-12h-9l1-8z""/>",
        ["printer"] = @"<path d=""M6 9V2h12v7""/><path d=""M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2""/><rect x=""6"" y=""14"" width=""12"" height=""8""/>",
        ["eye"] = @"<path d=""M2 12s3-7 10-7 10 7 10 7-3 7-10 7-10-7-10-7z""/><circle cx=""12"" cy=""12"" r=""3""/>",
        ["layers"] = @"<path d=""m12 2 10 5-10 5L2 7z""/><path d=""m2 17 10 5 10-5M2 12l10 5 10-5""/>",
        ["mappin"] = @"<path d=""M20 10c0 6-8 12-8 12S4 16 4 10a8 8 0 0 1 16 0z""/><circle cx=""12"" cy=""10"" r=""3""/>",
        ["gauge"] = @"<path d=""m12 14 4-4""/><path d=""M3.34 19a10 10 0 1 1 17.32 0""/>",
        ["moon"] = @"<path d=""M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9z""/>",
        ["home"] = @"<path d=""m3 9 9-7 9 7v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z""/><path d=""M9 22V12h6v10""/>",
        ["tasks"] = @"<path d=""M8 6h13M8 12h13M8 18h13""/><path d=""m3 6 1 1 2-2M3 12l1 1 2-2M3 18l1 1 2-2""/>",
        ["bell"] = @"<path d=""M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9""/><path d=""M10.3 21a1.94 1.94 0 0 0 3.4 0""/>",
        ["chart"] = @"<path d=""M3 3v18h18""/><path d=""M7 16v-5M12 16V8M17 16v-9""/>",
        ["chat"] = @"<path d=""M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z""/>",
        ["share"] = @"<circle cx=""18"" cy=""5"" r=""3""/><circle cx=""6"" cy=""12"" r=""3""/><circle cx=""18"" cy=""19"" r=""3""/><path d=""m8.6 13.5 6.8 4M15.4 6.5l-6.8 4""/>",
        ["panel"] = @"<rect x=""3"" y=""3"" width=""18"" height=""18"" rx=""2""/><path d=""M9 3v18""/>",
        ["form"] = @"<rect x=""4"" y=""3"" width=""16"" height=""18"" rx=""2""/><path d=""M8 8h8M8 12h8M8 16h5""/>",
        ["txt"] = @"<path d=""M4 7V4h16v3M9 20h6M12 4v16""/>",
        ["hash"] = @"<path d=""M4 9h16M4 15h16M10 3 8 21M16 3l-2 18""/>",
        ["toggle"] = @"<rect x=""2"" y=""6"" width=""20"" height=""12"" rx=""6""/><circle cx=""16"" cy=""12"" r=""3""/>",
        ["listc"] = @"<path d=""M3 6h.01M3 12h.01M3 18h.01M8 6h13M8 12h13M8 18h13""/>",
        ["multi"] = @"<rect x=""3"" y=""5"" width=""6"" height=""6"" rx=""1""/><path d=""m4 15 2 2 3-3M13 6h8M13 12h8M13 18h8""/>",
        ["db"] = @"<ellipse cx=""12"" cy=""5"" rx=""9"" ry=""3""/><path d=""M3 5v14c0 1.66 4 3 9 3s9-1.34 9-3V5""/><path d=""M3 12c0 1.66 4 3 9 3s9-1.34 9-3""/>",
        ["calc"] = @"<rect x=""4"" y=""2"" width=""16"" height=""20"" rx=""2""/><path d=""M8 6h8M8 14h.01M12 14h.01M16 14h.01M8 18h.01M12 18h.01M16 18h.01M8 10h.01M12 10h.01M16 10h.01""/>",
        ["lock"] = @"<rect x=""3"" y=""11"" width=""18"" height=""11"" rx=""2""/><path d=""M7 11V7a5 5 0 0 1 10 0v4""/>",
        ["image"] = @"<rect x=""3"" y=""3"" width=""18"" height=""18"" rx=""2""/><circle cx=""9"" cy=""9"" r=""2""/><path d=""m21 15-3.09-3.09a2 2 0 0 0-2.82 0L6 21""/>",
        ["globe"] = @"<circle cx=""12"" cy=""12"" r=""9""/><path d=""M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18""/>",
        ["up"] = @"<path d=""m18 15-6-6-6 6""/>",
        ["down"] = @"<path d=""m6 9 6 6 6-6""/>",
        ["zap"] = @"<path d=""M13 2 3 14h9l-1 8 10-12h-9l1-8z""/>",
        ["thermo"] = @"<path d=""M14 4v10.54a4 4 0 1 1-4 0V4a2 2 0 0 1 4 0z""/>",
        ["activity"] = @"<path d=""M22 12h-4l-3 9L9 3l-3 9H2""/>",
        ["repeat"] = @"<path d=""m17 2 4 4-4 4""/><path d=""M3 11v-1a4 4 0 0 1 4-4h14M7 22l-4-4 4-4""/><path d=""M21 13v1a4 4 0 0 1-4 4H3""/>",
        ["sparkles"] = @"<path d=""M12 3l1.9 5.8L20 11l-6.1 2.2L12 19l-1.9-5.8L4 11l6.1-2.2z""/>",
        ["sheet"] = @"<path d=""M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z""/><path d=""M14 2v6h6M8 13h8M8 17h8M12 13v8""/>",
        ["expand"] = @"<path d=""m7 15 5 5 5-5M7 9l5-5 5 5""/>",
        ["collapse"] = @"<path d=""m7 20 5-5 5 5M7 4l5 5 5-5""/>",
        ["move"] = @"<path d=""M5 9l-3 3 3 3M9 5l3-3 3 3M15 19l-3 3-3-3M19 9l3 3-3 3M2 12h20M12 2v20""/>",
        ["dollar"] = @"<path d=""M12 2v20M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6""/>",
        ["box"] = @"<path d=""M21 8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z""/><path d=""M3.3 7 12 12l8.7-5M12 22V12""/>",
        ["clipboard"] = @"<rect x=""8"" y=""2"" width=""8"" height=""4"" rx=""1""/><path d=""M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2""/><path d=""m9 14 2 2 4-4""/>",
    };

    private static readonly Dictionary<string, string> Ills = new(StringComparer.Ordinal)
    {
        ["motor"] = @"<ellipse class=""shadow"" cx=""120"" cy=""162"" rx=""92"" ry=""7""/><rect class=""bdy2"" x=""62"" y=""140"" width=""30"" height=""14"" rx=""3""/><rect class=""bdy2"" x=""148"" y=""140"" width=""30"" height=""14"" rx=""3""/><g class=""shake""><rect class=""bdy"" x=""56"" y=""62"" width=""128"" height=""80"" rx=""16""/><path class=""fine"" d=""M76 68v68M88 68v68M100 68v68M112 68v68M124 68v68M136 68v68M148 68v68M160 68v68""/><rect class=""bdy"" x=""180"" y=""72"" width=""22"" height=""60"" rx=""8""/><path class=""fine"" d=""M186 80v44M192 80v44""/><rect class=""bdy2"" x=""98"" y=""44"" width=""46"" height=""20"" rx=""5""/><circle class=""acc blink"" cx=""136"" cy=""54"" r=""3.2""/><path class=""fine"" d=""M106 50h18M106 57h12""/><circle class=""bdy"" cx=""58"" cy=""102"" r=""38""/><circle class=""bdy2"" cx=""58"" cy=""102"" r=""25""/><g class=""fine""><circle cx=""58"" cy=""70"" r=""1.5""/><circle cx=""58"" cy=""134"" r=""1.5""/><circle cx=""26"" cy=""102"" r=""1.5""/><circle cx=""90"" cy=""102"" r=""1.5""/></g><g class=""spin""><circle class=""accb"" cx=""58"" cy=""102"" r=""10""/><path class=""stk"" d=""M58 92v-8M58 112v8M48 102h-8M68 102h8M51 95l-6-6M65 109l6 6M51 109l-6 6M65 95l6-6""/><rect class=""acc"" x=""56"" y=""91"" width=""4"" height=""6"" rx=""1""/></g><rect class=""bdy2"" x=""12"" y=""96"" width=""22"" height=""12"" rx=""3""/><path class=""accs flowd"" d=""M14 102h18""/></g><path class=""accs rise"" d=""M92 38q5-6 0-11t0-11""/><path class=""accs rise d1"" d=""M130 36q5-6 0-11t0-11""/><path class=""accs rise d2"" d=""M164 40q5-6 0-11t0-11""/>",
        ["compresor"] = @"<ellipse class=""shadow"" cx=""120"" cy=""162"" rx=""92"" ry=""7""/><circle class=""bdy2"" cx=""70"" cy=""152"" r=""9""/><circle class=""bdy2"" cx=""172"" cy=""152"" r=""9""/><g class=""shake""><rect class=""bdy"" x=""34"" y=""98"" width=""172"" height=""50"" rx=""25""/><path class=""fine"" d=""M78 100v46M162 100v46M60 123h-8""/><rect class=""bdy"" x=""46"" y=""62"" width=""58"" height=""36"" rx=""9""/><path class=""fine"" d=""M56 66v28M64 66v28M72 66v28M80 66v28M88 66v28""/><g class=""spin""><circle class=""bdy2"" cx=""104"" cy=""80"" r=""8""/><path class=""stk"" d=""M104 74v12M98 80h12""/></g><path class=""accs flowd"" d=""M104 72L160 48M104 88L160 92""/><rect class=""bdy2"" x=""118"" y=""34"" width=""26"" height=""44"" rx=""4""/><path class=""fine"" d=""M118 42h26M118 50h26""/><rect class=""acc bob"" x=""122"" y=""56"" width=""18"" height=""10"" rx=""2""/><g class=""spin""><circle class=""bdy"" cx=""162"" cy=""70"" r=""24""/><circle class=""acc"" cx=""162"" cy=""70"" r=""5""/><path class=""stk"" d=""M162 50v40M142 70h40M148 56l28 28M176 56l-28 28""/></g><circle class=""bdy"" cx=""204"" cy=""84"" r=""13""/><path class=""acc needle"" d=""M202.6 85 L205.4 85 L204 74 Z""/><circle cx=""204"" cy=""85"" r=""2"" fill=""currentColor""/></g><circle class=""accs rise"" cx=""131"" cy=""26"" r=""3""/><circle class=""accs rise d1"" cx=""136"" cy=""24"" r=""2.5""/><circle class=""accs rise d2"" cx=""126"" cy=""25"" r=""2""/>",
        ["planta"] = @"<ellipse class=""shadow"" cx=""120"" cy=""162"" rx=""92"" ry=""7""/><rect class=""bdy2"" x=""28"" y=""142"" width=""184"" height=""12"" rx=""4""/><g class=""shake""><rect class=""bdy"" x=""36"" y=""58"" width=""168"" height=""86"" rx=""12""/><path class=""fine"" d=""M48 74h48M48 83h48M48 92h48M48 101h48M48 110h48M48 119h48M48 128h48""/><rect class=""bdy2"" x=""102"" y=""70"" width=""30"" height=""24"" rx=""4""/><rect class=""acc blink d4"" x=""107"" y=""75"" width=""20"" height=""7"" rx=""1.5""/><circle cx=""110"" cy=""88"" r=""1.8"" fill=""currentColor""/><circle cx=""117"" cy=""88"" r=""1.8"" fill=""currentColor""/><circle cx=""124"" cy=""88"" r=""1.8"" fill=""currentColor""/><path class=""acc pulse"" d=""M118 102l-9 15h8l-5 14 15-19h-8l6-10z""/><circle class=""accb"" cx=""168"" cy=""101"" r=""29""/><circle class=""fine"" cx=""168"" cy=""101"" r=""22""/><g class=""spin""><path class=""stk"" d=""M168 101c0-10 6-18 14-20M168 101c-9 5-19 4-24-2M168 101c9 5 12 15 9 22""/><circle cx=""168"" cy=""101"" r=""4"" fill=""currentColor""/></g><path class=""stk"" d=""M60 58V36h10""/><rect class=""bdy2"" x=""56"" y=""30"" width=""12"" height=""8"" rx=""2""/></g><circle class=""rise"" cx=""63"" cy=""22"" r=""5"" fill=""var(--ink-3)""/><circle class=""rise d1"" cx=""67"" cy=""20"" r=""6"" fill=""var(--ink-3)""/><circle class=""rise d2"" cx=""60"" cy=""21"" r=""4"" fill=""var(--ink-3)""/>",
        ["aire"] = @"<ellipse class=""shadow"" cx=""120"" cy=""162"" rx=""92"" ry=""7""/><rect class=""bdy2"" x=""52"" y=""146"" width=""20"" height=""10"" rx=""2""/><rect class=""bdy2"" x=""168"" y=""146"" width=""20"" height=""10"" rx=""2""/><g><rect class=""bdy"" x=""38"" y=""50"" width=""164"" height=""98"" rx=""14""/><circle class=""bdy2"" cx=""106"" cy=""99"" r=""40""/><circle class=""fine"" cx=""106"" cy=""99"" r=""31""/><circle class=""fine"" cx=""106"" cy=""99"" r=""21""/><g class=""spin"" style=""--spd:.6s""><path class=""accb"" d=""M106 99c-2-14 4-24 14-27 2 10-4 21-14 27z""/><path class=""accb"" d=""M106 99c14-2 24 4 27 14-10 2-21-4-27-14z""/><path class=""accb"" d=""M106 99c2 14-4 24-14 27-2-10 4-21 14-27z""/><path class=""accb"" d=""M106 99c-14 2-24-4-27-14 10-2 21 4 27 14z""/><circle cx=""106"" cy=""99"" r=""5"" fill=""currentColor""/></g><path class=""fine"" d=""M158 62v74M166 62v74M174 62v74M182 62v74M190 62v74""/><rect class=""bdy2"" x=""156"" y=""112"" width=""38"" height=""24"" rx=""3""/><circle class=""acc blink"" cx=""186"" cy=""122"" r=""2.8""/></g><path class=""accs wave"" d=""M206 78q8-7 16 0t16 0""/><path class=""accs wave d1"" d=""M206 98q8-7 16 0t16 0""/><path class=""accs wave d2"" d=""M206 118q8-7 16 0t16 0""/><g class=""spin-slow""><path class=""accs"" d=""M24 46v14M17 53h14M19 48l10 10M29 48l-10 10""/></g>",
        ["bomba"] = @"<ellipse class=""shadow"" cx=""120"" cy=""162"" rx=""92"" ry=""7""/><rect class=""bdy2"" x=""26"" y=""140"" width=""188"" height=""12"" rx=""4""/><g class=""shake""><rect class=""bdy"" x=""114"" y=""74"" width=""92"" height=""58"" rx=""14""/><path class=""fine"" d=""M128 80v46M138 80v46M148 80v46M158 80v46M168 80v46M178 80v46M188 80v46""/><rect class=""bdy2"" x=""102"" y=""94"" width=""14"" height=""18"" rx=""3""/><rect class=""bdy2"" x=""62"" y=""30"" width=""26"" height=""40"" rx=""3""/><rect class=""bdy"" x=""56"" y=""26"" width=""38"" height=""8"" rx=""3""/><rect class=""bdy2"" x=""10"" y=""94"" width=""30"" height=""22"" rx=""3""/><rect class=""bdy"" x=""8"" y=""88"" width=""8"" height=""34"" rx=""3""/><circle class=""bdy"" cx=""75"" cy=""104"" r=""36""/><circle class=""accb"" cx=""75"" cy=""104"" r=""26""/><g class=""spin"" style=""--spd:.8s""><path class=""stk"" d=""M75 104c4-9 12-14 20-14M75 104c9 4 14 12 14 20M75 104c-4 9-12 14-20 14M75 104c-9-4-14-12-14-20M75 104c7-6 16-7 22-4M75 104c-7 6-16 7-22 4""/><circle cx=""75"" cy=""104"" r=""5"" fill=""currentColor""/></g><path class=""accs flowd"" d=""M14 105h28M75 66V34""/></g><circle class=""acc rise"" cx=""72"" cy=""20"" r=""3""/><circle class=""acc rise d1"" cx=""79"" cy=""18"" r=""2.5""/><circle class=""acc rise d2"" cx=""68"" cy=""22"" r=""2""/>",
        ["montacargas"] = @"<ellipse class=""shadow"" cx=""120"" cy=""162"" rx=""92"" ry=""7""/><path class=""stk"" d=""M70 24v118M84 24v118"" style=""stroke-width:4""/><g class=""lift""><rect class=""bdy2"" x=""64"" y=""104"" width=""26"" height=""22"" rx=""3""/><path class=""stk"" d=""M64 134H28"" style=""stroke-width:5""/><rect class=""accb"" x=""30"" y=""100"" width=""40"" height=""32"" rx=""3""/><path class=""fine"" d=""M30 116h40M50 100v32""/></g><g><path class=""stk"" d=""M112 90 118 40h48l6 50""/><rect class=""bdy"" x=""92"" y=""88"" width=""96"" height=""44"" rx=""12""/><rect class=""bdy2"" x=""176"" y=""86"" width=""26"" height=""46"" rx=""8""/><path class=""stk"" d=""M132 88v-14h14M138 74l10-8""/><circle class=""acc blink d4"" cx=""142"" cy=""34"" r=""4.5""/><path class=""accs pulse"" d=""M134 28l-5-4M150 28l5-4M142 24v-6""/></g><g class=""spin"" style=""--spd:1.4s""><circle class=""bdy2"" cx=""114"" cy=""138"" r=""16""/><path class=""stk"" d=""M114 126v24M102 138h24""/><circle cx=""114"" cy=""138"" r=""3"" fill=""currentColor""/></g><g class=""spin"" style=""--spd:1.4s""><circle class=""bdy2"" cx=""174"" cy=""140"" r=""13""/><path class=""stk"" d=""M174 130v20M164 140h20""/><circle cx=""174"" cy=""140"" r=""2.5"" fill=""currentColor""/></g>",
        ["servidor"] = @"<ellipse class=""shadow"" cx=""120"" cy=""162"" rx=""92"" ry=""7""/><rect class=""bdy"" x=""70"" y=""16"" width=""100"" height=""144"" rx=""10""/><rect class=""bdy2"" x=""80"" y=""26"" width=""80"" height=""20"" rx=""3""/><rect class=""bdy2"" x=""80"" y=""52"" width=""80"" height=""20"" rx=""3""/><rect class=""bdy2"" x=""80"" y=""78"" width=""80"" height=""20"" rx=""3""/><rect class=""bdy2"" x=""80"" y=""104"" width=""80"" height=""20"" rx=""3""/><path class=""fine"" d=""M86 32v8M92 32v8M98 32v8M104 32v8M86 58v8M92 58v8M98 58v8M104 58v8M86 84v8M92 84v8M98 84v8M104 84v8""/><circle class=""acc blink"" cx=""146"" cy=""36"" r=""2.6""/><circle class=""blink d1"" cx=""153"" cy=""36"" r=""2.6"" fill=""var(--t-green)""/><circle class=""acc blink d2"" cx=""146"" cy=""62"" r=""2.6""/><circle class=""blink d3"" cx=""153"" cy=""62"" r=""2.6"" fill=""var(--t-green)""/><circle class=""acc blink d1"" cx=""146"" cy=""88"" r=""2.6""/><circle class=""blink"" cx=""153"" cy=""88"" r=""2.6"" fill=""var(--t-green)""/><circle class=""blink d4"" cx=""153"" cy=""114"" r=""2.6"" fill=""var(--t-amber)""/><g class=""spin"" style=""--spd:.5s""><circle class=""bdy2"" cx=""98"" cy=""114"" r=""8""/><path class=""stk"" d=""M98 107v14M91 114h14""/></g><rect class=""bdy2"" x=""80"" y=""132"" width=""80"" height=""18"" rx=""3""/><path class=""accs flowd"" d=""M170 50h46M170 90h40M24 70h46""/><circle class=""acc pulse"" cx=""218"" cy=""50"" r=""3.5""/><circle class=""acc pulse"" cx=""212"" cy=""90"" r=""3.5""/><circle class=""acc pulse"" cx=""22"" cy=""70"" r=""3.5""/>",
        ["vehiculo"] = @"<ellipse class=""shadow"" cx=""120"" cy=""162"" rx=""92"" ry=""7""/><g class=""shake""><path class=""bdy"" d=""M26 122v-26l18-6 20-28h70l26 30h34a12 12 0 0 1 12 12v18z""/><path class=""bdy2"" d=""M72 70h28v22H58zM108 70h22l20 22h-42z""/><path class=""fine"" d=""M104 96v24M30 106h10M196 106h10""/><circle class=""acc blink"" cx=""204"" cy=""104"" r=""3.5""/><rect class=""bdy2"" x=""20"" y=""116"" width=""200"" height=""10"" rx=""4""/></g><g class=""spin"" style=""--spd:.7s""><circle class=""bdy2"" cx=""66"" cy=""132"" r=""18""/><path class=""stk"" d=""M66 118v28M52 132h28M56 122l20 20M76 122l-20 20""/><circle cx=""66"" cy=""132"" r=""4"" fill=""currentColor""/></g><g class=""spin"" style=""--spd:.7s""><circle class=""bdy2"" cx=""176"" cy=""132"" r=""18""/><path class=""stk"" d=""M176 118v28M162 132h28M166 122l20 20M186 122l-20 20""/><circle cx=""176"" cy=""132"" r=""4"" fill=""currentColor""/></g><path class=""accs flowd"" d=""M8 140h30M202 140h30""/>",
    };

    private static readonly Dictionary<string, (string Acc, string Bg)> Tones = new(StringComparer.Ordinal)
    {
        ["blue"] = ("var(--t-blue)", "var(--t-blue-bg)"),
        ["violet"] = ("var(--t-violet)", "var(--t-violet-bg)"),
        ["green"] = ("var(--t-green)", "var(--t-green-bg)"),
        ["amber"] = ("var(--t-amber)", "var(--t-amber-bg)"),
        ["rose"] = ("var(--t-rose)", "var(--t-rose-bg)"),
        ["slate"] = ("var(--t-slate)", "var(--t-slate-bg)"),
    };

    /// <summary>Claves de las ilustraciones disponibles.</summary>
    public static IReadOnlyCollection<string> IllKeys => Ills.Keys;

    /// <summary>Icono de trazo de 24x24 (tamanio en px opcional).</summary>
    public static MarkupString I(string name, int? size = null)
    {
        var w = size is int s ? $" width=\"{s}\" height=\"{s}\"" : string.Empty;
        var p = Paths.TryGetValue(name, out var v) ? v : Paths["box"];
        return new MarkupString($"<svg{w} viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">{p}</svg>");
    }

    /// <summary>
    /// Ilustracion animada de 240x180. <paramref name="state"/>: run | slow (en mantenimiento) | stop (fuera de servicio).
    /// <paramref name="mini"/> = quieta hasta pasar el mouse; <paramref name="draw"/> = trazo de entrada al abrir.
    /// </summary>
    public static MarkupString Ill(string? key, string? tone, string state = "run", bool mini = false, bool draw = false, string? cls = null)
    {
        var t = tone is not null && Tones.TryGetValue(tone, out var tv) ? tv : Tones["blue"];
        var body = key is not null && Ills.TryGetValue(key, out var b) ? b : Ills["motor"];
        if (draw) { body = DrawRegex().Replace(body, "pathLength=\"1\" class=\"$1"); }
        var c = "eqsvg" + (mini ? " mini" : string.Empty) + (draw ? " draw" : string.Empty)
            + (state == "slow" ? " st-slow" : state == "stop" ? " st-stop" : string.Empty) + (cls is null ? string.Empty : " " + cls);
        return new MarkupString($"<svg class=\"{c}\" viewBox=\"0 0 240 180\" style=\"--acc:{t.Acc};--acc-bg:{t.Bg};color:var(--ink)\">{body}</svg>");
    }

    [GeneratedRegex("class=\"(bdy2?|stk|accb)")]
    private static partial Regex DrawRegex();
}
