namespace DsaOptimization.Trees;

/// <summary>
/// Self-balancing AVL Binary Search Tree.
/// Guarantees O(log n) worst-case insertion and retrieval by maintaining
/// a height balance factor in [-1, 1] via single and double tree rotations.
/// </summary>
public class AvlBinaryTree<T> where T : IComparable<T>
{
    private sealed class Node
    {
        public T Value { get; }
        public Node? Left { get; set; }
        public Node? Right { get; set; }
        public int Height { get; set; } = 1;

        public Node(T value) => Value = value;
    }

    private Node? _root;
    public int Count { get; private set; }

    public void Insert(T value)
    {
        if (value is null) throw new ArgumentNullException(nameof(value));
        _root = InsertInternal(_root, value);
    }

    public bool Contains(T value)
    {
        if (value is null) return false;

        var current = _root;
        while (current is not null)
        {
            int cmp = value.CompareTo(current.Value);
            if (cmp == 0) return true;
            current = cmp < 0 ? current.Left : current.Right;
        }

        return false;
    }

    public IReadOnlyList<T> InOrderTraversal()
    {
        var result = new List<T>(Count);
        TraverseInOrder(_root, result);
        return result;
    }

    public int TreeHeight => GetHeight(_root);

    private Node InsertInternal(Node? node, T value)
    {
        if (node is null)
        {
            Count++;
            return new Node(value);
        }

        int cmp = value.CompareTo(node.Value);
        if (cmp < 0)
        {
            node.Left = InsertInternal(node.Left, value);
        }
        else if (cmp > 0)
        {
            node.Right = InsertInternal(node.Right, value);
        }
        else
        {
            // Ignore duplicate keys to keep tree keys unique
            return node;
        }

        UpdateHeight(node);
        return Rebalance(node, value);
    }

    private static Node Rebalance(Node node, T insertedValue)
    {
        int balance = GetBalanceFactor(node);

        // Left-Left (LL) Case
        if (balance > 1 && insertedValue.CompareTo(node.Left!.Value) < 0)
        {
            return RotateRight(node);
        }

        // Right-Right (RR) Case
        if (balance < -1 && insertedValue.CompareTo(node.Right!.Value) > 0)
        {
            return RotateLeft(node);
        }

        // Left-Right (LR) Case
        if (balance > 1 && insertedValue.CompareTo(node.Left!.Value) > 0)
        {
            node.Left = RotateLeft(node.Left!);
            return RotateRight(node);
        }

        // Right-Left (RL) Case
        if (balance < -1 && insertedValue.CompareTo(node.Right!.Value) < 0)
        {
            node.Right = RotateRight(node.Right!);
            return RotateLeft(node);
        }

        return node;
    }

    private static Node RotateRight(Node y)
    {
        Node x = y.Left!;
        Node? t2 = x.Right;

        x.Right = y;
        y.Left = t2;

        UpdateHeight(y);
        UpdateHeight(x);
        return x;
    }

    private static Node RotateLeft(Node x)
    {
        Node y = x.Right!;
        Node? t2 = y.Left;

        y.Left = x;
        x.Right = t2;

        UpdateHeight(x);
        UpdateHeight(y);
        return y;
    }

    private static int GetHeight(Node? node) => node?.Height ?? 0;

    private static int GetBalanceFactor(Node? node) =>
        node is null ? 0 : GetHeight(node.Left) - GetHeight(node.Right);

    private static void UpdateHeight(Node node) =>
        node.Height = 1 + Math.Max(GetHeight(node.Left), GetHeight(node.Right));

    private static void TraverseInOrder(Node? node, List<T> output)
    {
        if (node is null) return;
        TraverseInOrder(node.Left, output);
        output.Add(node.Value);
        TraverseInOrder(node.Right, output);
    }
}
