# Synthgate

A desktop app for building and simulating logic circuits, made as my bachelor thesis at LBTU (Latvia University of Life Sciences and Technologies, 2026).

The idea came from Logisim: I wanted a simpler tool for students who are just starting with logic gates and number systems. You drag gates onto a canvas, connect them with wires and see the result right away. You can also type a Boolean formula and the app builds the circuit for you.

The UI is in Latvian.

## Features

- Drag and drop 7 gate types onto the canvas: AND, OR, NOT, NAND, NOR, XOR, XNOR
- Connect gates with wires and run the simulation
- Generate a circuit from a Boolean formula, for example `A AND (B OR C)` or `NOT (A XOR B)`
- Truth table for the current circuit, opened in a separate window
- Number system converter: binary, octal, hexadecimal and decimal, updated as you type
- Zoom, event log, collapsible side panels

## Tech

- C#, .NET 8, WPF
- No external packages

## Project structure

```
Synthgate/
├── Models/          circuit model, no UI code
│   ├── LogicComponent.cs   abstract base class for all components
│   ├── Gate.cs             abstract gate with Process()
│   ├── Gates.cs            AND, OR, NOT, NAND, NOR, XOR, XNOR
│   ├── Ports.cs, Wire.cs, WireService.cs
├── Services/
│   ├── GateFactory.cs      creates a gate from its name (factory)
│   ├── GateService.cs      keeps the list of gates in the circuit
│   ├── FormulaParser.cs    tokenizer + recursive descent parser, builds a tree from a formula
│   └── NumberConverter.cs  number system conversion, no UI dependencies
├── CanvasController.cs     drawing, dragging, wiring, simulation on the canvas
├── MainWindow.xaml(.cs)    main window
├── FormulaDialog.xaml(.cs) formula input dialog
└── TruthTableWindow.cs     truth table window
```

The logic (models and services) is kept separate from WPF, so it can be reused and tested without the UI.

## How to run

1. Open `Synthgate.sln` in Visual Studio 2022 (Windows, .NET 8 SDK).
2. Press F5.

## What I would improve next

- Split `CanvasController` into smaller classes (rendering, wiring, simulation). It grew too big during development.
- Move the UI to MVVM with data binding instead of code-behind.
- Add unit tests for `FormulaParser`, the gates and `NumberConverter`.
- Undo / Redo (the buttons are there, the logic is not yet).
- Save and load circuits to a file.
