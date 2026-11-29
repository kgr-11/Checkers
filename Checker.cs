using Checkers.GA;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.Eventing.Reader;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Security.Permissions;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace Checkers
{

    public static class Checker
    {
        //функция проверки: можно ли ходить выбранной шашкой
        public static bool IsPossibleMakeMoveChecker(Node checker, Node[,] game_place, in CurrentStep current_step)
        {
            bool res = false;
            // 1. Проверяем саму шашку -просто шашку/дамка
            // а. смотрим можно ли ей сделать тихий ход - без рубки
            // б. можно ли ей сделать рубку -  если да, значит этой шашкой можно ходить без дальнейших проверок
            foreach (var neighbor in checker.neighbors)
            {
                //если это дамка и если пустая клетка - тихий ход
                //без разницы в каком направлении
                if (neighbor.Value == 0 && checker.IsKing)
                {
                    res = true;
                    //проверка рубки дамкой 
                    if (Check_Kill(checker, current_step))
                        return true;
                }
                // если не дамка, то важно направление
                else if (!checker.IsKing && neighbor.Value == 0)
                {
                    //если ход белых, то ходим в сторону понижения номера клетки
                    if (current_step == CurrentStep.White && neighbor.Number < checker.Number
                        //если ход черных, то ходим в сторону повышения номера клетки
                        || current_step == CurrentStep.Black && neighbor.Number > checker.Number)
                    {
                        res = true;
                    }
                }
                //если на соседней клетке соперник - проверяем можно ли срубить
                else if ((current_step == CurrentStep.White && (neighbor.Value == -1 || neighbor.Value == -2))
                    || (current_step == CurrentStep.Black && (neighbor.Value == 1 || neighbor.Value == 2)))
                {
                    //проверка рубки выбранной
                    if (Check_Kill(checker, current_step))
                        return true;
                }
            }

            // 2. если у выбранной шашки нет рубки
            // надо проверить остальных этого же цвета, ведь если у них есть рубка, то данной шашкой ходить нельзя
            for (int i = 0; i < game_place.GetLength(0); i++)
            {
                for (int j = 0; j < game_place.GetLength(1); j++)
                {
                    if ((current_step == CurrentStep.White && (game_place[i, j].Value == 1 || game_place[i, j].Value == 2))
                    || (current_step == CurrentStep.Black && (game_place[i, j].Value == -1 || game_place[i, j].Value == -2)))
                    {
                        //здесь проверяем шашку, можно ли ей срубить
                        if (Check_Kill(game_place[i, j], in current_step))
                            return false;
                    }
                }
            }
            return res;
        }

        //функция проверки: можно ли срубить выбранной шашкой - проверяем с помощью обхода графа в ширину
        // ! не важно мульти килл или просто рубка
        public static bool Check_Kill(Node checker, in CurrentStep current_step)
        {
            if (!checker.IsKing)
            {
                Queue<Node> queue = new Queue<Node>();
                HashSet<Node> visited = new HashSet<Node>();
                queue.Enqueue(checker);
                do
                {
                    Node node = queue.Dequeue();
                    if (!visited.Contains(node))
                        visited.Add(node);
                    //перебираем соседей
                    foreach (var neighbor in node.neighbors)
                    {
                        //если одна диагональ + клетка свободна + мы в ней не были -> идем как бы в нее, если мы дамка
                        // если дамка, то все ок, просто раньше выйдем из цикла
                        if (Node.IsSameDiagonal(checker, neighbor) && neighbor.Value == 0 && !queue.Contains(neighbor))
                        {
                            queue.Enqueue(neighbor);
                        }
                        //если одна диагональ и в соседней клетке соперник -> проверка: можно ли срубить
                        else if (Node.IsSameDiagonal(checker, neighbor) &&
                            ((current_step == CurrentStep.White && (neighbor.Value == -1 || neighbor.Value == -2))
                            || (current_step == CurrentStep.Black && (neighbor.Value == 1 || neighbor.Value == 2))))
                        {
                            //перебираем соседей соперника на поиск за ним пустой клетки, чтобы туда встать = как бу срубить
                            foreach (var neighbor_opponent in neighbor.neighbors)
                            {
                                if (neighbor_opponent == node)
                                    continue;
                                //если сосед соперника пустая клетка и на той же диагонали, что наша шашка -> можно рубить
                                if (neighbor_opponent.Value == 0 && Node.IsSameDiagonal(checker, neighbor_opponent))
                                    return true;
                            }
                        }
                    }
                } while (queue.Count > 0 && checker.IsKing);
                return false;
            }
            else
            {
                Queue<Node> queue = new Queue<Node>();
                HashSet<Node> visited = new HashSet<Node>();
                queue.Enqueue(checker);
                do
                {
                    Node node = queue.Dequeue();
                    if (!visited.Contains(node))
                        visited.Add(node);
                    //перебираем соседей
                    //перебор соседей
                    foreach (var neighbor in node.neighbors)
                    {
                        //ищем соседа на одной диагонали + другого цвета(соперника) + ту строну не ходили(т.е. сосед не в списке посещенных)- пробуем срубить
                        if (Node.IsSameDiagonal(checker, neighbor) && !visited.Contains(neighbor) &&
                            ((current_step == CurrentStep.White && (neighbor.Value == -1 || neighbor.Value == -2))
                            || (current_step == CurrentStep.Black && (neighbor.Value == 1 || neighbor.Value == 2))))
                        {
                            //перебираем соседей соперника и хотим найти пустую клетку, чтобы туда встать 
                            foreach (var neighbor_opp in neighbor.neighbors)
                            {
                                if (neighbor_opp == node)
                                    continue;
                                //если клетка пустая+ одна диагональ с текущим node`м -> рубим соседа
                                if (neighbor_opp.Value == 0 && Node.IsSameDiagonal(node, neighbor_opp))
                                {
                                    return true;
                                }
                            }
                        }
                        //если выше условие не работает, то если мы дамка, просто идем дальше в разрешённые стороны
                        //если соседняя клетка пустая+соседняя клетка не посещалась одна диагональ соседа с хз с кем
                        else if (neighbor.Value == 0 && !visited.Contains(neighbor) && Node.IsSameDiagonal(neighbor, checker))
                        {
                            queue.Enqueue(neighbor);//встаем в пустую клетку
                        }
                    }
                    } while (queue.Count > 0 && checker.IsKing);
                return false;
            }
        }

        private static Sides detectSide(Node me, Node neighbor)
        {
            if (me.Number - neighbor.Number == 9)
                return Sides.TopLeft;
            else if (me.Number - neighbor.Number == 7)
                return Sides.TopRight;
            else if (me.Number - neighbor.Number == -7)
                return Sides.BottomLeft;
            else
                return Sides.BottomRight;
        }

        enum Sides { 
            TopLeft,
            TopRight,
            BottomLeft,
            BottomRight
        }
        //функция установки допустимых ходов для выбранной шашки
        //функция срабатывает после всех проверок
        //устанавливает временные значения как возможные ходы, если эта функция вызвалась, значит они точно есть
        public static List<List<Node>> SetPossibleStep(Node checker, Node[,] game_place, in CurrentStep current_step)
        {
            // 1. устанавливаем сначала ходы для сруба
            // если рубить нельзя,
            // то тогда только устанавливаем варианты тихих ходов
            if (Check_Kill(checker, in current_step))
            {
                Queue<Node> queue = new Queue<Node>();
                queue.Enqueue(checker);
                HashSet<Node> visited = new HashSet<Node>();
                Dictionary<Node,Node>parents=new Dictionary<Node,Node>();
                parents[checker] = null;
                Dictionary<Sides,int> countKill_side = new Dictionary<Sides, int>();
                countKill_side[Sides.TopRight] = 0;
                countKill_side[Sides.TopLeft] = 0;
                countKill_side[Sides.BottomLeft] = 0;
                countKill_side[Sides.BottomRight] = 0;
                //главное не есть 2 подряд с одной диагонали
                do
                {
                    Node node=queue.Dequeue();
                    //отмечаем узел как помеченным
                    if (!visited.Contains(node))
                        visited.Add(node);
                    //перебираем соседей
                    foreach (var neighbor in node.neighbors)
                    {
                        //если соперник + не были ли там - проверяем можем ли срубить
                        if (Node.IsSameDiagonal(checker, neighbor) && !visited.Contains(neighbor) &&
                         ((current_step == CurrentStep.White && (neighbor.Value == -1 || neighbor.Value == -2))
                         || (current_step == CurrentStep.Black && (neighbor.Value == 1 || neighbor.Value == 2))))
                        {
                            //перебираем соседей соперника и хотим найти пустую клетку, чтобы туда встать 
                            foreach (var neighbor_opp in neighbor.neighbors)
                            {
                                if (neighbor_opp == node)
                                    continue;
                                var side = detectSide(node, neighbor);
                                //если клетка пустая+ одна диагональ с текущим node`м -> рубим соседа
                                if (neighbor_opp.Value == 0 && Node.IsSameDiagonal(checker, neighbor_opp)&& countKill_side[side] == 0)
                                {
                                    //добавляем соседа в список, чтобы случайно не пойти в то направление 
                                    visited.Add(neighbor);
                                    //запоминаем предков откуда пришли
                                    parents[neighbor] = node;
                                    parents[neighbor_opp] = neighbor;
                                    queue.Enqueue(neighbor_opp);//встаем в пустую клетку
                                    countKill_side[side] = 1;
                                    neighbor_opp.Value = 100;
                                }

                            }
                        }
                        else if (neighbor.Value == 0 && !visited.Contains(neighbor) && Node.IsSameDiagonal(neighbor, checker)&&checker.IsKing)
                        {
                            parents[neighbor] = node;
                            neighbor.Value = 100;
                            queue.Enqueue(neighbor);//встаем в пустую клетку
                        }
                    }

                } while (queue.Count > 0 && checker.IsKing);

                //здесь надо правильно разгрести то, что было установлено выше
                if (checker.IsKing)//в случае дамки, есть доп проверки
                {
                    // 1. убираем ходы, которые вообще не относятся к рубки - node, у которых нет предка противника
                    //обход в глубину

                    //функция определяющая есть ли у узла предок противник
                    CurrentStep currentStep_copy = current_step;
                    Predicate<Node> IsHasNodeParentOpp = delegate (Node node)
                    {
                        var parent = parents[node];
                        while (parent is not null)
                        {
                            if ((currentStep_copy == CurrentStep.White && (parent.Value == -1 || parent.Value == -2))
                         || (currentStep_copy == CurrentStep.Black && (parent.Value == 1 || parent.Value == 2)))
                                return true;
                            parent = parents[parent];
                        }
                        return false;
                    };
                    //имеет ли узел ребенка противника
                    Predicate<Node> IsHasNodeChildOpp = delegate (Node node)
                    {
                        while (true)
                        {
                            KeyValuePair<Node, Node> pair = parents.FirstOrDefault(kv => kv.Value == node, new KeyValuePair<Node, Node>(null, null));
                            if (pair.Key is null)//если значение по умолчанию - дошли до конца
                            {
                                break;
                            }
                            else if ((currentStep_copy == CurrentStep.White && (pair.Key.Value == -1 || pair.Key.Value == -2))
                         || (currentStep_copy == CurrentStep.Black && (pair.Key.Value == 1 || pair.Key.Value == 2)))
                            {
                                return true;
                            }
                            node = pair.Key;
                        }
                        return false;
                    };

                    {
                        visited.Clear();
                        Stack<Node> stack = new Stack<Node>();
                        stack.Push(checker);
                        while (stack.Count > 0)
                        {
                            Node node = stack.Peek();
                            if (!visited.Contains(node))
                                visited.Add(node);

                            bool flag = true;
                            foreach (var neighbor in node.neighbors)
                            {
                                if (!visited.Contains(neighbor) && Node.IsSameDiagonal(checker, neighbor)&&parents.ContainsKey(neighbor))
                                {
                                    stack.Push(neighbor);
                                    flag = false;
                                    break;
                                }
                            }
                            if (flag)
                            {
                                //исходная шашка и соперник вне очереди
                                if (node == checker || (currentStep_copy == CurrentStep.White && (node.Value == -1 || node.Value == -2))
                         || (currentStep_copy == CurrentStep.Black && (node.Value == 1 || node.Value == 2)))
                                {
                                    goto metka;
                                }
                                if (IsHasNodeChildOpp(node))
                                {
                                    node.Value = -100;//чтобы сюда не пытались сходить, это временный костыль
                                }
                                else if (!IsHasNodeParentOpp(node))
                                {
                                    node.Value = 0;
                                    //удаляем узел из словаря
                                    parents.Remove(node);
                                }
                            metka:
                                stack.Pop();
                            }
                        }
                    }
                    // 2. проверка наличия киллов из текущих ходов
                    // будем анализировать прям все 4 направления от checker
                    foreach (var neighbor_checker in checker.neighbors)
                    {
                        if (!parents.ContainsKey(neighbor_checker))//если этого узла нет в словаре, даже не рассматриваем
                            continue;
                        //для каждого направления делаем обход в глубину - проверяем есть ли Kill
                        visited.Clear();
                        Stack<Node> stack = new Stack<Node>();
                        stack.Push(neighbor_checker);
                        bool IsHaveKill = false;
                        while (stack.Count > 0)
                        {
                            Node node = stack.Peek();
                            if (!visited.Contains(node))
                                visited.Add(node);

                            bool flag = true;
                            foreach (var neighbor in node.neighbors)
                            {
                                if (!visited.Contains(neighbor) && Node.IsSameDiagonal(checker, neighbor) && parents.ContainsKey(neighbor)&&node!=checker)
                                {
                                    stack.Push(neighbor);
                                    flag = false;
                                    break;
                                }
                            }
                            if (flag)
                            {
                                if (node.Value != 100||node==checker||node.Value==-100)
                                    goto metka;
                                node.Value=checker.Value;
                                if (Check_Kill(node, current_step))//проверяем можно ли кого-то кильнуть из этого узла
                                {
                                    IsHaveKill = true;
                                }
                                node.Value = 100;
                            metka:
                                stack.Pop();
                            }
                        }
                        if (IsHaveKill)
                        {
                            visited.Clear();
                            stack = new Stack<Node>();
                            stack.Push(neighbor_checker);
                            while (stack.Count > 0)
                            {
                                Node node = stack.Peek();
                                if (!visited.Contains(node))
                                    visited.Add(node);

                                bool flag = true;
                                foreach (var neighbor in node.neighbors)
                                {
                                    if (!visited.Contains(neighbor) && Node.IsSameDiagonal(checker, neighbor) && parents.ContainsKey(neighbor) && node != checker)
                                    {
                                        stack.Push(neighbor);
                                        flag = false;
                                        break;
                                    }
                                }
                                if (flag)
                                {
                                    if (node.Value != 100 || node == checker || node.Value == -100)
                                        goto metka;
                                    node.Value = checker.Value;
                                    if (!Check_Kill(node, current_step))//проверяем можно ли кого-то кильнуть из этого узла
                                    {
                                        node.Value = 0;
                                    }
                                    else
                                    {
                                        node.Value = 100;
                                    }
                                metka:
                                    stack.Pop();
                                }
                            }
                        }
                    }
                }
                foreach (var pair in parents)
                {
                    if (pair.Key.Value == -100)
                        pair.Key.Value = 0;
                }
                //теперь находим все пути до узлов, в значениях которых стоят 100
                Func<Node, List<Node>> getPath = delegate (Node node)
                {
                    List<Node> path = new List<Node>() { node };
                    var parent = parents[node];
                    while (parent is not null)
                    {
                        path.Insert(0, parent);
                        parent = parents[parent];
                    }
                    return path;
                };
                List<List<Node>> list_step = new List<List<Node>>();
                //обходим словарь
                foreach (var pair in parents)
                {
                    if (pair.Key.Value == 100)
                    {
                        list_step.Add(getPath(pair.Key));
                    }
                }
                return list_step;
            }
            // 2. рубить нечего, устанавливаем значения для тихого хода - ход по прямой - с помощью обхода в ширину
            // для обычной шашки, это ход на следующую клетку
            // для дамки пока не упрется куда-нибудь
            else
            {
                List<List<Node>> list_step = new List<List<Node>>();
                Queue<Node> queue = new Queue<Node>();
                HashSet<Node> visited = new HashSet<Node>();
                queue.Enqueue(checker);
                do
                {
                    Node node = queue.Dequeue();
                    if (!visited.Contains(node))
                        visited.Add(node);
                    //перебор соседей
                    foreach (var neighbor in node.neighbors)
                    {
                        //если клетка пустая и на одной диагонали с выбранной ДАМКОЙ, то устанавливаем временные значения, что туда можно ходить
                        if (neighbor.Value == 0 && checker.IsKing && Node.IsSameDiagonal(checker, neighbor))
                        {
                            neighbor.Value = 100;
                            list_step.Add(new List<Node> { checker, neighbor });
                            queue.Enqueue(neighbor);
                        }
                        //если соседняя клетка для выбранной ШАШКИ пустая, то проверяем можно ли туда ходить, т.к. ходить нельзя
                        // Не проверяем на одной ли диагонали, т.к. при первой итерации все соседи на одной диагонали для шашки,
                        // а после итерации цикл просто прекратится
                        else if (neighbor.Value == 0 && !checker.IsKing)
                        {
                            //если ход белых, то ходим в сторону понижения номера клетки
                            if (current_step == CurrentStep.White && neighbor.Number < checker.Number
                                //если ход черных, то ходим в сторону повышения номера клетки
                                || current_step == CurrentStep.Black && neighbor.Number > checker.Number)
                            {
                                neighbor.Value = 100;
                                list_step.Add(new List<Node> { checker, neighbor });
                            }
                        }
                    }

                } while (queue.Count() > 0 && checker.IsKing);
                return list_step;
            }
        }
    }
}