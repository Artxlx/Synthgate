using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Synthgate
{
    // Ieejas mezgls. Dubultklikšķis pārslēdz 0/1.
    public class InputNode
    {
        private static int _counter = 1;
        public int Id { get; } = _counter++;
        public bool Value { get; set; } = false;
        public OutputPort Output { get; } = new OutputPort();
        public string Label { get; set; }
        public InputNode(string label) { Label = label; Output.Data = false; }
    }

    // Izejas mezgls, rāda shēmas rezultātu.
    public class OutputNode
    {
        private static int _counter = 1;
        public int Id { get; } = _counter++;
        public InputPort Input { get; } = new InputPort();
        public string Label { get; set; }
        public OutputNode(string label) { Label = label; }
    }

    public class CanvasController
    {
        private readonly Canvas _canvas;
        private readonly GateService _gateService;
        private readonly WireService _wireService;

        // Pārvietošana
        private UIElement? _dragging;
        private Point _dragOffset;

        // Izvēle: var būt Gate Border, InputNode Border vai OutputNode Border
        private Border? _selected;
        private string _selectedType = ""; // "gate", "input", "output"

        // Vadu zīmēšana
        private Ellipse? _wireFromPort;
        private OutputPort? _wireFromOutput;
        private Line? _tempLine;

        // Gate vizuālie elementi
        private readonly Dictionary<int, Border> _idToBorder = new();
        private readonly Dictionary<int, List<Ellipse>> _idToInputPorts = new();
        private readonly Dictionary<int, Ellipse> _idToOutputPort = new();
        private readonly Dictionary<int, Line> _wireIdToLine = new();

        // InputNode un OutputNode
        private readonly List<InputNode> _inputNodes = new();
        private readonly List<OutputNode> _outputNodes = new();
        private readonly Dictionary<int, Border> _inputNodeBorders = new();
        private readonly Dictionary<int, Border> _outputNodeBorders = new();
        private readonly Dictionary<int, Ellipse> _inputNodeOutPorts = new();
        private readonly Dictionary<int, Ellipse> _outputNodeInPorts = new();

        private int _inputLabelIdx = 0;
        private int _outputLabelIdx = 0;

        public CanvasController(Canvas canvas)
        {
            _canvas = canvas;
            _gateService = new GateService();
            _wireService = new WireService();
            _canvas.MouseMove += Canvas_MouseMove;
            _canvas.MouseRightButtonDown += (s, e) => DeselectAll();
            // Canvas_MouseUp noņemts: Canvas pārtver pirms porta klikšķa
        }

        // Šo izsauc MainWindow, lai uzliktu vārtus uz canvas
        public void PlaceGate(string typeName, double x, double y)
        {
            if (typeName == "input") { PlaceInputNode(x, y); return; }
            if (typeName == "output") { PlaceOutputNode(x, y); return; }

            Gate? gate = GateFactory.Create(typeName);
            if (gate == null) return;

            int cnt = gate.Type == GateType.Not ? 1 : 2;
            for (int i = 0; i < cnt; i++)
                gate.Inputs.Add(new InputPort { Data = false });
            gate.Process();
            gate.CanvasX = x;
            gate.CanvasY = y;
            _gateService.AddGate(gate);
            BuildGateVisual(gate);
        }

        // Parsē formulu, izvieto vārtus un uzreiz tos savieno.
        // Piemēram "A AND B": ieejas A un B -> AND -> izeja Q
        public void PlaceGatesFromFormula(string formula)
        {
            // 1. Parso formulu kā koku
            var tree = FormulaParser.ParseTree(formula);
            if (tree == null) return;

            // 2. Atrod visus unikālos mainīgos
            var varNames = new List<string>();
            CollectVars(tree, varNames);
            varNames = varNames.Distinct().OrderBy(v => v).ToList();

            // 3. Izveido InputNode katram mainīgajam
            var varToNode = new Dictionary<string, InputNode>();
            double inX = 60, inY = 80;
            foreach (var v in varNames)
            {
                var node = new InputNode(v);
                _inputNodes.Add(node);
                BuildInputNodeVisual(node, inX, inY);
                varToNode[v] = node;
                inY += 80;
            }

            // 4. Rekursīvi izveido Gate vizuāļus pa kolonnām
            //    un savāc savienojumu sarakstu
            var connections = new List<(OutputPort from, InputPort to,
                                        Ellipse fromEll, Ellipse toEll)>();
            int col = 0;
            BuildTreeVisual(tree, varToNode, ref col, 80,
                            connections, out _);

            // 5. Izveido OutputNode
            double rootX = 250 + col * 130;
            double rootY = 80 + (varNames.Count - 1) * 40;
            var outNode = new OutputNode("Q");
            _outputNodes.Add(outNode);
            BuildOutputNodeVisual(outNode, rootX + 150, rootY);

            // Savieno sakni ar OutputNode
            if (tree.Gate != null && _idToOutputPort.TryGetValue(tree.Gate.Id, out var rootOutPort)
                && _outputNodeInPorts.TryGetValue(outNode.Id, out var outInPort))
            {
                var wire = _wireService.Connect(tree.Gate.Output, outNode.Input);
                var line = MakeWireLine(
                    Canvas.GetLeft(rootOutPort) + 5, Canvas.GetTop(rootOutPort) + 5,
                    Canvas.GetLeft(outInPort) + 5, Canvas.GetTop(outInPort) + 5);
                _wireIdToLine[wire.Id] = line;
                _canvas.Children.Add(line);
            }

            // 6. Zīmē visus savāktos savienojumus
            foreach (var (from, to, fromEll, toEll) in connections)
            {
                var wire = _wireService.Connect(from, to);
                var line = MakeWireLine(
                    Canvas.GetLeft(fromEll) + 5, Canvas.GetTop(fromEll) + 5,
                    Canvas.GetLeft(toEll) + 5, Canvas.GetTop(toEll) + 5);
                _wireIdToLine[wire.Id] = line;
                _canvas.Children.Add(line);
            }

            RunSimulation();
        }

        // Savāc mainīgo nosaukumus no koka
        private void CollectVars(ParseNode node, List<string> vars)
        {
            if (node.IsVar) { vars.Add(node.VarName); return; }
            foreach (var c in node.Children) CollectVars(c, vars);
        }

        // Rekursīvi izveido vizuāļus un savāc savienojumus
        // Atgriež izejas Ellipse un OutputPort šī mezgla izejā
        private void BuildTreeVisual(
            ParseNode node,
            Dictionary<string, InputNode> varToNode,
            ref int col, double startY,
            List<(OutputPort, InputPort, Ellipse, Ellipse)> connections,
            out Ellipse? myOutPort)
        {
            myOutPort = null;

            // Mainīgais: izejas ports ir InputNode porta izeja
            if (node.IsVar)
            {
                if (varToNode.TryGetValue(node.VarName, out var inNode)
                    && _inputNodeOutPorts.TryGetValue(inNode.Id, out var op))
                    myOutPort = op;
                return;
            }

            if (node.Gate == null) return;

            // Rekursīvi apstrādā bērnus
            var childOutPorts = new List<Ellipse>();
            var childOutLogic = new List<OutputPort>();
            int myCol = col;

            foreach (var child in node.Children)
            {
                int childCol = col;
                BuildTreeVisual(child, varToNode, ref col, startY,
                                connections, out var childPort);
                if (childPort != null)
                {
                    childOutPorts.Add(childPort);
                    // Iegūst atbilstošo OutputPort loģiku
                    if (child.IsVar && varToNode.TryGetValue(child.VarName, out var vn))
                        childOutLogic.Add(vn.Output);
                    else if (child.Gate != null)
                        childOutLogic.Add(child.Gate.Output);
                }
            }

            // Izvieto šo Gate pa labi no bērniem
            myCol = col;
            double gx = 250 + myCol * 130;
            double gy = startY + node.Children.Count > 0
                ? startY
                : 80;

            // Centrē starp bērniem
            if (node.Children.Count > 0)
            {
                double firstY = 0, lastY = 0;
                bool got = false;
                foreach (var child in node.Children)
                {
                    if (child.IsVar && varToNode.TryGetValue(child.VarName, out var vn2)
                        && _inputNodeBorders.TryGetValue(vn2.Id, out var vb))
                    {
                        double cy = Canvas.GetTop(vb) + 22;
                        if (!got) { firstY = cy; got = true; }
                        lastY = cy;
                    }
                    else if (child.Gate != null
                             && _idToBorder.TryGetValue(child.Gate.Id, out var gb))
                    {
                        double cy = Canvas.GetTop(gb) + 25;
                        if (!got) { firstY = cy; got = true; }
                        lastY = cy;
                    }
                }
                if (got) gy = (firstY + lastY) / 2.0 - 25;
            }

            node.Gate.Inputs.Clear();
            for (int i = 0; i < node.Children.Count; i++)
                node.Gate.Inputs.Add(new InputPort { Data = false });
            node.Gate.Process();
            node.Gate.CanvasX = gx;
            node.Gate.CanvasY = gy;
            _gateService.AddGate(node.Gate);
            BuildGateVisual(node.Gate);
            col++;

            // Savāc savienojumus bērns → šis Gate
            if (_idToInputPorts.TryGetValue(node.Gate.Id, out var inPorts))
            {
                for (int i = 0; i < childOutPorts.Count && i < inPorts.Count
                               && i < childOutLogic.Count && i < node.Gate.Inputs.Count; i++)
                {
                    connections.Add((childOutLogic[i], node.Gate.Inputs[i],
                                     childOutPorts[i], inPorts[i]));
                }
            }

            // Izejošais ports šim Gate
            if (_idToOutputPort.TryGetValue(node.Gate.Id, out var op2))
                myOutPort = op2;
        }

        // Izveido vadu līniju
        private Line MakeWireLine(double x1, double y1, double x2, double y2)
        {
            var line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = Brushes.LimeGreen,
                StrokeThickness = 1.5
            };
            Canvas.SetZIndex(line, -1);
            return line;
        }

        private void PlaceInputNode(double x, double y)
        {
            string label = ((char)('A' + _inputLabelIdx++ % 26)).ToString();
            var node = new InputNode(label);
            _inputNodes.Add(node);
            BuildInputNodeVisual(node, x, y);
        }

        private void BuildInputNodeVisual(InputNode node, double x, double y)
        {
            var valTb = new TextBlock
            {
                Text = "0",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.Gray,
                Tag = "val",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var lblTb = new TextBlock
            {
                Text = node.Label,
                FontSize = 9,
                Foreground = Brushes.LightBlue,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var sp = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(lblTb);
            sp.Children.Add(valTb);

            var border = new Border
            {
                Tag = $"in:{node.Id}",
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(22),
                Background = new SolidColorBrush(Color.FromRgb(0x07, 0x15, 0x22)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x22, 0x88, 0xFF)),
                BorderThickness = new Thickness(2),
                Child = sp,
                Cursor = Cursors.Hand,
                ToolTip = "Dubultklikšķis = 0↔1  |  Delete = dzēst"
            };

            // Dubultklikšķis: pārslēdz vērtību
            border.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2)
                {
                    node.Value = !node.Value;
                    node.Output.Data = node.Value;
                    valTb.Text = node.Value ? "1" : "0";
                    valTb.Foreground = node.Value ? Brushes.LimeGreen : Brushes.Gray;
                    border.BorderBrush = node.Value
                        ? new SolidColorBrush(Color.FromRgb(0x00, 0xCC, 0x44))
                        : new SolidColorBrush(Color.FromRgb(0x22, 0x88, 0xFF));
                    RunSimulation();
                    e.Handled = true;
                    return;
                }
                // Vienklikšķis: izvēle + pārvietošana
                SelectBorder(border, "input");
                _dragging = border;
                _dragOffset = e.GetPosition(border);
                border.CaptureMouse();
                e.Handled = true;
            };
            border.MouseMove += (s, e) =>
            {
                if (_dragging != border) return;
                var pos = e.GetPosition(_canvas);
                double nx = pos.X - _dragOffset.X;
                double ny = pos.Y - _dragOffset.Y;
                Canvas.SetLeft(border, nx);
                Canvas.SetTop(border, ny);
                if (_inputNodeOutPorts.TryGetValue(node.Id, out var op))
                {
                    Canvas.SetLeft(op, nx + 44);
                    Canvas.SetTop(op, ny + 17);
                }
                UpdateInputNodeWires(node.Id);
            };
            border.MouseLeftButtonUp += (s, e) =>
            {
                if (_dragging == border)
                { border.ReleaseMouseCapture(); _dragging = null; }
            };

            Canvas.SetLeft(border, x);
            Canvas.SetTop(border, y);
            _canvas.Children.Add(border);
            _inputNodeBorders[node.Id] = border;

            // Izejošais ports
            var outPort = MakePort(false);
            outPort.Tag = $"in_out:{node.Id}";
            Canvas.SetLeft(outPort, x + 44);
            Canvas.SetTop(outPort, y + 17);
            _canvas.Children.Add(outPort);
            _inputNodeOutPorts[node.Id] = outPort;
            outPort.MouseLeftButtonDown += InputNodeOutPort_Click;
        }

        private void PlaceOutputNode(double x, double y)
        {
            string label = $"Q{_outputLabelIdx++}";
            var node = new OutputNode(label);
            _outputNodes.Add(node);
            BuildOutputNodeVisual(node, x, y);
        }

        private void BuildOutputNodeVisual(OutputNode node, double x, double y)
        {
            var valTb = new TextBlock
            {
                Text = "0",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.Gray,
                Tag = "val",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var lblTb = new TextBlock
            {
                Text = node.Label,
                FontSize = 9,
                Foreground = Brushes.LightGreen,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var sp = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(lblTb);
            sp.Children.Add(valTb);

            var border = new Border
            {
                Tag = $"out:{node.Id}",
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(22),
                Background = new SolidColorBrush(Color.FromRgb(0x07, 0x22, 0x10)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x22, 0xCC, 0x44)),
                BorderThickness = new Thickness(2),
                Child = sp,
                Cursor = Cursors.SizeAll,
                ToolTip = "Izejas mezgls  |  Delete = dzēst"
            };

            border.MouseLeftButtonDown += (s, e) =>
            {
                SelectBorder(border, "output");
                _dragging = border;
                _dragOffset = e.GetPosition(border);
                border.CaptureMouse();
                e.Handled = true;
            };
            border.MouseMove += (s, e) =>
            {
                if (_dragging != border) return;
                var pos = e.GetPosition(_canvas);
                double nx = pos.X - _dragOffset.X;
                double ny = pos.Y - _dragOffset.Y;
                Canvas.SetLeft(border, nx);
                Canvas.SetTop(border, ny);
                if (_outputNodeInPorts.TryGetValue(node.Id, out var ip))
                {
                    Canvas.SetLeft(ip, nx - 10);
                    Canvas.SetTop(ip, ny + 17);
                }
                UpdateOutputNodeWires(node.Id);
            };
            border.MouseLeftButtonUp += (s, e) =>
            {
                if (_dragging == border)
                { border.ReleaseMouseCapture(); _dragging = null; }
            };

            Canvas.SetLeft(border, x);
            Canvas.SetTop(border, y);
            _canvas.Children.Add(border);
            _outputNodeBorders[node.Id] = border;

            // Ienākošais ports
            var inPort = MakePort(true);
            inPort.Tag = $"out_in:{node.Id}";
            Canvas.SetLeft(inPort, x - 10);
            Canvas.SetTop(inPort, y + 17);
            _canvas.Children.Add(inPort);
            _outputNodeInPorts[node.Id] = inPort;
            inPort.MouseLeftButtonDown += OutputNodeInPort_Click;
        }

        private void BuildGateVisual(Gate gate)
        {
            const double W = 70, H = 50, PR = 5;
            double x = gate.CanvasX, y = gate.CanvasY;

            var nameTb = new TextBlock
            {
                Text = gate.Name,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var outTb = new TextBlock
            {
                Text = "0",
                FontSize = 9,
                Foreground = Brushes.Gray,
                Tag = "outval",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var sp = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(nameTb);
            sp.Children.Add(outTb);

            var bg = gate.Type switch
            {
                GateType.And or GateType.Nand => Color.FromRgb(0x1A, 0x2A, 0x4A),
                GateType.Or or GateType.Nor => Color.FromRgb(0x1A, 0x3A, 0x2A),
                GateType.Not => Color.FromRgb(0x4A, 0x2A, 0x1A),
                GateType.Xor or GateType.Xnor => Color.FromRgb(0x3A, 0x1A, 0x4A),
                _ => Color.FromRgb(0x2A, 0x2A, 0x2A)
            };

            var border = new Border
            {
                Tag = gate.Id,
                Width = W,
                Height = H,
                Background = new SolidColorBrush(bg),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x99)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(5),
                Child = sp,
                ContextMenu = BuildContextMenu(gate.Id)
            };

            border.MouseLeftButtonDown += Border_MouseDown;
            border.MouseMove += Border_MouseMove;
            border.MouseLeftButtonUp += Border_MouseUp;

            Canvas.SetLeft(border, x); Canvas.SetTop(border, y);
            _canvas.Children.Add(border);
            _idToBorder[gate.Id] = border;

            _idToInputPorts[gate.Id] = new List<Ellipse>();
            RebuildInputPorts(gate);

            var outPort = MakePort(false);
            outPort.Tag = gate.Id;
            Canvas.SetLeft(outPort, x + W); Canvas.SetTop(outPort, y + H / 2.0 - PR);
            _canvas.Children.Add(outPort);
            _idToOutputPort[gate.Id] = outPort;
            outPort.MouseLeftButtonDown += GateOutPort_Click;
        }

        private void RebuildInputPorts(Gate gate)
        {
            if (!_idToInputPorts.TryGetValue(gate.Id, out var list)) return;
            foreach (var p in list) _canvas.Children.Remove(p);
            list.Clear();

            if (!_idToBorder.TryGetValue(gate.Id, out var border)) return;
            const double H = 50, PR = 5;
            double bx = Canvas.GetLeft(border), by = Canvas.GetTop(border);
            int cnt = gate.Inputs.Count;

            for (int i = 0; i < cnt; i++)
            {
                var port = MakePort(true);
                port.Tag = (gate.Id, i);
                Canvas.SetLeft(port, bx - PR * 2);
                Canvas.SetTop(port, by + (H / (cnt + 1.0)) * (i + 1) - PR);
                _canvas.Children.Add(port);
                list.Add(port);
                port.MouseLeftButtonDown += GateInPort_Click;
            }
        }

        // Porta aplis
        private static Ellipse MakePort(bool isInput) => new()
        {
            Width = 10,
            Height = 10,
            Fill = isInput
                ? new SolidColorBrush(Color.FromRgb(0x22, 0x88, 0xFF))
                : new SolidColorBrush(Color.FromRgb(0x22, 0xCC, 0x66)),
            Stroke = Brushes.White,
            StrokeThickness = 1,
            Cursor = Cursors.Cross
        };

        // Konteksta izvēlne
        private ContextMenu BuildContextMenu(int gateId)
        {
            var m = new ContextMenu();
            var add = new MenuItem { Header = "➕  Pievienot ieeju" };
            add.Click += (s, e) =>
            {
                var g = _gateService.FindById(gateId);
                if (g == null || g.Type == GateType.Not) return;
                g.Inputs.Add(new InputPort { Data = false });
                g.Process(); RebuildInputPorts(g); RunSimulation();
            };
            var rem = new MenuItem { Header = "➖  Noņemt ieeju" };
            rem.Click += (s, e) =>
            {
                var g = _gateService.FindById(gateId);
                if (g == null || g.Inputs.Count <= 1) return;
                g.Inputs.RemoveAt(g.Inputs.Count - 1);
                g.Process(); RebuildInputPorts(g); RunSimulation();
            };
            var del = new MenuItem { Header = "🗑  Dzēst" };
            del.Click += (s, e) =>
            {
                if (_idToBorder.TryGetValue(gateId, out var b))
                { SelectBorder(b, "gate"); DeleteSelected(); }
            };
            m.Items.Add(add); m.Items.Add(rem);
            m.Items.Add(new Separator()); m.Items.Add(del);
            return m;
        }

        // Vadu zīmēšana

        // Klikšķis uz Gate izejas porta
        private void GateOutPort_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Ellipse ell || ell.Tag is not int gateId) return;
            var gate = _gateService.FindById(gateId);
            if (gate == null) return;
            StartWire(ell, gate.Output, e);
        }

        // Klikšķis uz InputNode izejas porta
        private void InputNodeOutPort_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Ellipse ell) return;
            if (ell.Tag is not string tag || !tag.StartsWith("in_out:")) return;
            int id = int.Parse(tag.Split(':')[1]);
            var node = _inputNodes.FirstOrDefault(n => n.Id == id);
            if (node == null) return;
            StartWire(ell, node.Output, e);
        }

        // Klikšķis uz Gate ieejas porta: pabeidz vadu
        private void GateInPort_Click(object sender, MouseButtonEventArgs e)
        {
            if (_wireFromOutput == null) return;
            if (sender is not Ellipse inEll) return;
            if (inEll.Tag is not ValueTuple<int, int> tag) return;
            var toGate = _gateService.FindById(tag.Item1);
            if (toGate == null || tag.Item2 >= toGate.Inputs.Count) return;
            FinishWire(inEll, toGate.Inputs[tag.Item2], e);
        }

        // Klikšķis uz OutputNode ieejas porta: pabeidz vadu
        private void OutputNodeInPort_Click(object sender, MouseButtonEventArgs e)
        {
            if (_wireFromOutput == null) return;
            if (sender is not Ellipse inEll) return;
            if (inEll.Tag is not string tag || !tag.StartsWith("out_in:")) return;
            int id = int.Parse(tag.Split(':')[1]);
            var node = _outputNodes.FirstOrDefault(n => n.Id == id);
            if (node == null) return;
            FinishWire(inEll, node.Input, e);
        }

        private void StartWire(Ellipse fromEll, OutputPort fromOut, MouseButtonEventArgs e)
        {
            _wireFromPort = fromEll;
            _wireFromOutput = fromOut;
            double sx = Canvas.GetLeft(fromEll) + 5;
            double sy = Canvas.GetTop(fromEll) + 5;
            _tempLine = new Line
            {
                X1 = sx,
                Y1 = sy,
                X2 = sx,
                Y2 = sy,
                Stroke = Brushes.LimeGreen,
                StrokeThickness = 1.5,
                StrokeDashArray = new DoubleCollection { 4, 2 }
            };
            _canvas.Children.Add(_tempLine);
            e.Handled = true;
        }

        private void FinishWire(Ellipse inEll, InputPort toInput, MouseButtonEventArgs e)
        {
            var wire = _wireService.Connect(_wireFromOutput!, toInput);
            _canvas.Children.Remove(_tempLine);
            _tempLine = null;

            var line = new Line
            {
                X1 = Canvas.GetLeft(_wireFromPort!) + 5,
                Y1 = Canvas.GetTop(_wireFromPort!) + 5,
                X2 = Canvas.GetLeft(inEll) + 5,
                Y2 = Canvas.GetTop(inEll) + 5,
                Stroke = Brushes.LimeGreen,
                StrokeThickness = 1.5
            };
            Canvas.SetZIndex(line, -1);
            _canvas.Children.Add(line);
            _wireIdToLine[wire.Id] = line;

            _wireFromPort = null;
            _wireFromOutput = null;
            RunSimulation();
            e.Handled = true;
        }

        // Pagaidu līnija seko pelei
        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (_tempLine == null) return;
            var pos = e.GetPosition(_canvas);
            _tempLine.X2 = pos.X;
            _tempLine.Y2 = pos.Y;
        }

        // Atcel vadu ar Escape: izsauc MainWindow
        // Noņem izvēli no visiem elementiem
        public void DeselectAll()
        {
            if (_selected == null) return;
            if (_selectedType == "gate")
                _selected.BorderBrush = new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x99));
            else if (_selectedType == "input")
                _selected.BorderBrush = new SolidColorBrush(Color.FromRgb(0x22, 0x88, 0xFF));
            else
                _selected.BorderBrush = new SolidColorBrush(Color.FromRgb(0x22, 0xCC, 0x44));
            _selected = null; _selectedType = "";
        }

        public void CancelWire()
        {
            if (_tempLine != null)
            {
                _canvas.Children.Remove(_tempLine);
                _tempLine = null;
                _wireFromPort = null;
                _wireFromOutput = null;
            }
        }

        // Vārtu pārvietošana
        private void Border_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var b = (Border)sender;
            SelectBorder(b, "gate");
            _dragging = b;
            _dragOffset = e.GetPosition(b);
            b.CaptureMouse();
            e.Handled = true;
        }

        private void Border_MouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging != sender) return;
            var b = (Border)sender;
            var pos = e.GetPosition(_canvas);
            double nx = pos.X - _dragOffset.X;
            double ny = pos.Y - _dragOffset.Y;
            Canvas.SetLeft(b, nx); Canvas.SetTop(b, ny);

            if (b.Tag is not int id) return;
            var gate = _gateService.FindById(id);
            if (gate != null) { gate.CanvasX = nx; gate.CanvasY = ny; }

            const double H = 50, PR = 5;
            if (_idToInputPorts.TryGetValue(id, out var inP))
            {
                int cnt = inP.Count;
                for (int i = 0; i < cnt; i++)
                {
                    Canvas.SetLeft(inP[i], nx - PR * 2);
                    Canvas.SetTop(inP[i], ny + (H / (cnt + 1.0)) * (i + 1) - PR);
                }
            }
            if (_idToOutputPort.TryGetValue(id, out var op))
            {
                Canvas.SetLeft(op, nx + 70);
                Canvas.SetTop(op, ny + H / 2.0 - PR);
            }
            UpdateGateWires(id);
        }

        private void Border_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_dragging == sender)
            { ((Border)sender).ReleaseMouseCapture(); _dragging = null; }
        }

        // Atjaunina vadu pozīcijas
        private void UpdateGateWires(int gateId)
        {
            var gate = _gateService.FindById(gateId);
            if (gate == null) return;
            foreach (var w in _wireService.GetAll())
            {
                if (!_wireIdToLine.TryGetValue(w.Id, out var ln)) continue;
                if (_idToOutputPort.TryGetValue(gateId, out var op) && w.StartPort == gate.Output)
                { ln.X1 = Canvas.GetLeft(op) + 5; ln.Y1 = Canvas.GetTop(op) + 5; }
                if (_idToInputPorts.TryGetValue(gateId, out var inP))
                    for (int i = 0; i < inP.Count; i++)
                        if (i < gate.Inputs.Count && w.EndPort == gate.Inputs[i])
                        { ln.X2 = Canvas.GetLeft(inP[i]) + 5; ln.Y2 = Canvas.GetTop(inP[i]) + 5; }
            }
        }

        private void UpdateInputNodeWires(int nodeId)
        {
            var node = _inputNodes.FirstOrDefault(n => n.Id == nodeId);
            if (node == null || !_inputNodeOutPorts.TryGetValue(nodeId, out var op)) return;
            foreach (var w in _wireService.GetAll())
                if (w.StartPort == node.Output && _wireIdToLine.TryGetValue(w.Id, out var ln))
                { ln.X1 = Canvas.GetLeft(op) + 5; ln.Y1 = Canvas.GetTop(op) + 5; }
        }

        private void UpdateOutputNodeWires(int nodeId)
        {
            var node = _outputNodes.FirstOrDefault(n => n.Id == nodeId);
            if (node == null || !_outputNodeInPorts.TryGetValue(nodeId, out var ip)) return;
            foreach (var w in _wireService.GetAll())
                if (w.EndPort == node.Input && _wireIdToLine.TryGetValue(w.Id, out var ln))
                { ln.X2 = Canvas.GetLeft(ip) + 5; ln.Y2 = Canvas.GetTop(ip) + 5; }
        }

        // Izvēle
        private void SelectBorder(Border border, string type)
        {
            // Atiestata iepriekšējā krāsu
            if (_selected != null)
            {
                if (_selectedType == "gate")
                    _selected.BorderBrush = new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x99));
                else if (_selectedType == "input")
                    _selected.BorderBrush = new SolidColorBrush(Color.FromRgb(0x22, 0x88, 0xFF));
                else
                    _selected.BorderBrush = new SolidColorBrush(Color.FromRgb(0x22, 0xCC, 0x44));
            }
            _selected = border;
            _selectedType = type;
            _selected.BorderBrush = Brushes.Cyan;
        }

        // Dzēšana (Gate, InputNode, OutputNode)
        public void DeleteSelected()
        {
            if (_selected == null) return;

            // Dzēš Gate
            if (_selectedType == "gate" && _selected.Tag is int gateId)
            {
                var gate = _gateService.FindById(gateId);
                if (gate != null)
                {
                    // Dzēš visus saistītos vadus
                    var wires = _wireService.GetAll()
                        .Where(w => w.StartPort == gate.Output ||
                                    gate.Inputs.Any(inp => w.EndPort == inp))
                        .ToList();
                    foreach (var w in wires)
                    {
                        if (_wireIdToLine.TryGetValue(w.Id, out var ln))
                        { _canvas.Children.Remove(ln); _wireIdToLine.Remove(w.Id); }
                        _wireService.Disconnect(w.Id);
                    }
                }
                if (_idToInputPorts.TryGetValue(gateId, out var ports))
                { foreach (var p in ports) _canvas.Children.Remove(p); _idToInputPorts.Remove(gateId); }
                if (_idToOutputPort.TryGetValue(gateId, out var outp))
                { _canvas.Children.Remove(outp); _idToOutputPort.Remove(gateId); }
                _gateService.RemoveGate(gateId);
                _idToBorder.Remove(gateId);
            }

            // Dzēš InputNode
            else if (_selectedType == "input" && _selected.Tag is string inTag
                     && inTag.StartsWith("in:"))
            {
                int nodeId = int.Parse(inTag.Split(':')[1]);
                var node = _inputNodes.FirstOrDefault(n => n.Id == nodeId);
                if (node != null)
                {
                    // Dzēš vadus no šī InputNode
                    var wires = _wireService.GetAll()
                        .Where(w => w.StartPort == node.Output).ToList();
                    foreach (var w in wires)
                    {
                        if (_wireIdToLine.TryGetValue(w.Id, out var ln))
                        { _canvas.Children.Remove(ln); _wireIdToLine.Remove(w.Id); }
                        _wireService.Disconnect(w.Id);
                    }
                    _inputNodes.Remove(node);
                }
                if (_inputNodeOutPorts.TryGetValue(nodeId, out var op))
                { _canvas.Children.Remove(op); _inputNodeOutPorts.Remove(nodeId); }
                _inputNodeBorders.Remove(nodeId);
            }

            // Dzēš OutputNode
            else if (_selectedType == "output" && _selected.Tag is string outTag
                     && outTag.StartsWith("out:"))
            {
                int nodeId = int.Parse(outTag.Split(':')[1]);
                var node = _outputNodes.FirstOrDefault(n => n.Id == nodeId);
                if (node != null)
                {
                    var wires = _wireService.GetAll()
                        .Where(w => w.EndPort == node.Input).ToList();
                    foreach (var w in wires)
                    {
                        if (_wireIdToLine.TryGetValue(w.Id, out var ln))
                        { _canvas.Children.Remove(ln); _wireIdToLine.Remove(w.Id); }
                        _wireService.Disconnect(w.Id);
                    }
                    _outputNodes.Remove(node);
                }
                if (_outputNodeInPorts.TryGetValue(nodeId, out var ip))
                { _canvas.Children.Remove(ip); _outputNodeInPorts.Remove(nodeId); }
                _outputNodeBorders.Remove(nodeId);
            }

            _canvas.Children.Remove(_selected);
            _selected = null;
            _selectedType = "";
        }

        // Simulācija
        public void RunSimulation()
        {
            // 1. Nodod InputNode vērtības
            foreach (var node in _inputNodes)
                node.Output.Data = node.Value;

            // 2+3. Atkārtoti propagē un aprēķina (kaskādes atbalsts)
            for (int pass = 0; pass < 8; pass++)
            {
                _wireService.PropagateAll();
                foreach (var gate in _gateService.GetAll())
                    gate.Process();
            }
            _wireService.PropagateAll();

            // Atjaunina Gate vizuālu
            foreach (var (gateId, border) in _idToBorder)
            {
                var gate = _gateService.FindById(gateId);
                if (gate == null) continue;
                if (border.Child is StackPanel sp)
                    foreach (var tb in sp.Children.OfType<TextBlock>())
                        if (tb.Tag?.ToString() == "outval")
                        {
                            tb.Text = gate.Output.Data ? "1" : "0";
                            tb.Foreground = gate.Output.Data ? Brushes.LimeGreen : Brushes.Gray;
                        }
                if (_idToOutputPort.TryGetValue(gateId, out var op))
                    op.Fill = gate.Output.Data
                        ? new SolidColorBrush(Color.FromRgb(0x00, 0xCC, 0x44))
                        : new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44));
                foreach (var w in _wireService.GetAll())
                    if (w.StartPort == gate.Output && _wireIdToLine.TryGetValue(w.Id, out var ln))
                        ln.Stroke = gate.Output.Data ? Brushes.LimeGreen
                            : new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44));
            }

            // Atjaunina OutputNode vizuālu
            foreach (var node in _outputNodes)
            {
                if (!_outputNodeBorders.TryGetValue(node.Id, out var nb)) continue;
                bool val = node.Input.Data;
                if (nb.Child is StackPanel sp)
                    foreach (var tb in sp.Children.OfType<TextBlock>())
                        if (tb.Tag?.ToString() == "val")
                        {
                            tb.Text = val ? "1" : "0";
                            tb.Foreground = val ? Brushes.LimeGreen : Brushes.Gray;
                        }
                foreach (var w in _wireService.GetAll())
                    if (w.EndPort == node.Input && _wireIdToLine.TryGetValue(w.Id, out var ln))
                        ln.Stroke = val ? Brushes.LimeGreen
                            : new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44));
            }

            // Atjaunina InputNode vadu krāsas
            foreach (var node in _inputNodes)
                foreach (var w in _wireService.GetAll())
                    if (w.StartPort == node.Output && _wireIdToLine.TryGetValue(w.Id, out var ln))
                        ln.Stroke = node.Value ? Brushes.LimeGreen
                            : new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44));
        }

        public Gate? GetSelectedGate() =>
            _selected?.Tag is int id ? _gateService.FindById(id) : null;
        public IReadOnlyList<Gate> GetAllGates() => _gateService.GetAll();

        public void ClearAll()
        {
            _canvas.Children.Clear();
            _gateService.Clear();
            _wireService.Clear();
            _idToBorder.Clear();
            _idToInputPorts.Clear();
            _idToOutputPort.Clear();
            _wireIdToLine.Clear();
            _inputNodes.Clear();
            _outputNodes.Clear();
            _inputNodeBorders.Clear();
            _outputNodeBorders.Clear();
            _inputNodeOutPorts.Clear();
            _outputNodeInPorts.Clear();
            _selected = null;
            _selectedType = "";
            _tempLine = null;
            _wireFromPort = null;
            _wireFromOutput = null;
        }

        // Patiesuma tabula: iet cauri visām 2^n ieeju kombinācijām
        public TruthTableData? GenerateTruthTable()
        {
            if (_inputNodes.Count == 0 || _outputNodes.Count == 0)
                return null;

            var data = new TruthTableData();
            foreach (var n in _inputNodes) data.Inputs.Add(n.Label);
            foreach (var n in _outputNodes) data.Outputs.Add(n.Label);

            int inputCount = _inputNodes.Count;
            int rowCount = 1 << inputCount; // 2^n

            // Saglabā sākotnējās vērtības
            var saved = _inputNodes.Select(n => n.Value).ToArray();

            for (int mask = 0; mask < rowCount; mask++)
            {
                // Iestata ieejas pēc bitmask (MSB kreisajā pusē)
                for (int i = 0; i < inputCount; i++)
                {
                    bool v = ((mask >> (inputCount - 1 - i)) & 1) == 1;
                    _inputNodes[i].Value = v;
                    _inputNodes[i].Output.Data = v;
                }
                RunSimulation();

                var row = new TruthTableRow();
                foreach (var n in _inputNodes) row.InputVals.Add(n.Value);
                foreach (var n in _outputNodes) row.OutputVals.Add(n.Input.Data);
                data.Rows.Add(row);
            }

            // Atjauno sākotnējās vērtības
            for (int i = 0; i < inputCount; i++)
            {
                _inputNodes[i].Value = saved[i];
                _inputNodes[i].Output.Data = saved[i];
            }
            RunSimulation();
            return data;
        }
    }

    // Patiesuma tabulas dati
    public class TruthTableData
    {
        public List<string> Inputs { get; } = new();
        public List<string> Outputs { get; } = new();
        public List<TruthTableRow> Rows { get; } = new();
    }

    public class TruthTableRow
    {
        public List<bool> InputVals { get; } = new();
        public List<bool> OutputVals { get; } = new();
    }
}
